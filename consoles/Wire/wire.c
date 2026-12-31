// See wire.h. One thread does all of it, a connection after the other, so that nothing of mbedTLS is ever touched by two.
// It never enters .NET: the game asks once a frame what came.

#include "wire.h"

#include <arpa/inet.h>
#include <errno.h>
#include <fcntl.h>
#include <netdb.h>
#include <netinet/in.h>
#include <netinet/tcp.h>
#include <stdbool.h>
#include <stdlib.h>
#include <string.h>
#include <sys/socket.h>
#include <time.h>
#include <unistd.h>

#include "mbedtls/ctr_drbg.h"
#include "mbedtls/entropy.h"
#include "mbedtls/platform_time.h"
#include "mbedtls/sha1.h"
#include "mbedtls/ssl.h"
#include "mbedtls/x509_crt.h"

#define MOST 6
#define STACK (64 * 1024)
#define CHUNK 4096
#define MOST_UNREAD (256 * 1024)    // more, and the server waits
#define MOST_UNSENT (64 * 1024)
#define OPENING_MS 20000
#define CLOSING_MS 3000
#define STOPPING_MS 600
#define ADDRESS_MS (5 * 60 * 1000)
#define CLOCK_SLACK (24 * 60 * 60)

// --- what each console has of its own ---

#if defined(__SWITCH__)
#include <switch.h>
typedef Mutex Lock;
static void lock_make(Lock *lock) { mutexInit(lock); }
static void lock_take(Lock *lock) { mutexLock(lock); }
static void lock_give(Lock *lock) { mutexUnlock(lock); }
static void rest(int ms) { svcSleepThread(ms * 1000000LL); }
static int64_t now_ms(void) { return armTicksToNs(armGetSystemTick()) / 1000000; }
static int chance(uint8_t *to, int size) { randomGet(to, size); return 1; }
static int network_begin(void) { Result said = socketInitializeDefault(); return R_FAILED(said) ? (int)said : 0; }
static void network_end(void) { socketExit(); }
static Thread s_thread;
static void work(void *);
static int thread_begin(void)
{
    // After the game in the queue of its own core, and on another when there is one
    Result said = threadCreate(&s_thread, work, NULL, NULL, STACK, 0x3B, -2);
    if (R_SUCCEEDED(said))
        said = threadStart(&s_thread);
    return R_FAILED(said) ? (int)said : 0;
}
static void thread_wait(void) { threadWaitForExit(&s_thread); threadClose(&s_thread); }

#elif defined(__3DS__)
#include <3ds.h>
#include <malloc.h>
#define SOC_BYTES (256 * 1024)
typedef LightLock Lock;
static void lock_make(Lock *lock) { LightLock_Init(lock); }
static void lock_take(Lock *lock) { LightLock_Lock(lock); }
static void lock_give(Lock *lock) { LightLock_Unlock(lock); }
static void rest(int ms) { svcSleepThread(ms * 1000000LL); }
static int64_t now_ms(void) { return svcGetSystemTick() / CPU_TICKS_PER_MSEC; }
static bool s_is_ps, s_is_sslc;
static int chance(uint8_t *to, int size)
{
    return (s_is_ps && R_SUCCEEDED(PS_GenerateRandomBytes(to, size))) || (s_is_sslc && R_SUCCEEDED(sslcGenerateRandomData(to, size)));
}
static void *s_soc;
static int network_begin(void)
{
    // Which of the two a program may ask depends on how it was started
    s_is_ps = R_SUCCEEDED(psInit());
    s_is_sslc = !s_is_ps && R_SUCCEEDED(sslcInit(0));
    s_soc = memalign(0x1000, SOC_BYTES);
    return s_soc ? (int)socInit(s_soc, SOC_BYTES) : -1;
}
static void network_end(void)
{
    socExit();
    free(s_soc);
    if (s_is_ps)
        psExit();
    if (s_is_sslc)
        sslcExit();
}
static Thread s_thread;
static void work(void *);
static int thread_begin(void)
{
    // A thread gives way to one before it alone: this one has what the game leaves of each frame
    s32 mine = 0x30;
    svcGetThreadPriority(&mine, CUR_THREAD_HANDLE);
    s_thread = threadCreate(work, NULL, STACK, mine < 0x3E ? mine + 1 : 0x3F, -2, false);
    return s_thread ? 0 : -1;
}
static void thread_wait(void) { threadJoin(s_thread, U64_MAX); threadFree(s_thread); }

#elif defined(__vita__)
#include <psp2/kernel/processmgr.h>
#include <psp2/kernel/rng.h>
#include <psp2/kernel/threadmgr.h>
#include <psp2/net/net.h>
#include <psp2/net/netctl.h>
#include <psp2/sysmodule.h>
#define NET_BYTES (256 * 1024)
typedef SceKernelLwMutexWork Lock;
static void lock_make(Lock *lock) { sceKernelCreateLwMutex(lock, "wire", 0, 0, NULL); }
static void lock_take(Lock *lock) { sceKernelLockLwMutex(lock, 1, NULL); }
static void lock_give(Lock *lock) { sceKernelUnlockLwMutex(lock, 1); }
static void rest(int ms) { sceKernelDelayThread(ms * 1000); }
static int64_t now_ms(void) { return sceKernelGetProcessTimeWide() / 1000; }
static int chance(uint8_t *to, int size)
{
    // It gives 64 bytes at once
    for (int at = 0; at < size; at += 64)
        if (sceKernelGetRandomNumber(to + at, size - at < 64 ? size - at : 64) < 0)
            return 0;
    return 1;
}
static uint8_t s_net[NET_BYTES] __attribute__((aligned(64)));
static int network_begin(void)
{
    sceSysmoduleLoadModule(SCE_SYSMODULE_NET);
    if (sceNetShowNetstat() == (int)SCE_NET_ERROR_ENOTINIT)
    {
        SceNetInitParam param = { s_net, sizeof s_net, 0 };
        int said = sceNetInit(&param);
        if (said < 0)
            return said;
    }
    sceNetCtlInit();    // which .NET may have done already
    return 0;
}
static void network_end(void) { }
static SceUID s_thread;
static void work(void *);
static int run(SceSize size, void *with) { work(NULL); return 0; }
static int thread_begin(void)
{
    s_thread = sceKernelCreateThread("wire", run, 0x10000100 + 10, STACK, 0, 0, NULL);
    return s_thread < 0 ? s_thread : sceKernelStartThread(s_thread, 0, NULL);
}
static void thread_wait(void) { sceKernelWaitThreadEnd(s_thread, NULL, NULL); sceKernelDeleteThread(s_thread); }

#else   // a PC, for the tests
#include <pthread.h>
#include <sys/random.h>
typedef pthread_mutex_t Lock;
static void lock_make(Lock *lock) { pthread_mutex_init(lock, NULL); }
static void lock_take(Lock *lock) { pthread_mutex_lock(lock); }
static void lock_give(Lock *lock) { pthread_mutex_unlock(lock); }
static void rest(int ms) { usleep(ms * 1000); }
static int64_t now_ms(void) { struct timespec t; clock_gettime(CLOCK_MONOTONIC, &t); return t.tv_sec * 1000LL + t.tv_nsec / 1000000; }
static int chance(uint8_t *to, int size) { return getrandom(to, size, 0) == size; }
static int network_begin(void) { return 0; }
static void network_end(void) { }
static pthread_t s_thread;
static void work(void *);
static void *run(void *with) { work(NULL); return NULL; }
static int thread_begin(void) { return pthread_create(&s_thread, NULL, run, NULL); }
static void thread_wait(void) { pthread_join(s_thread, NULL); }
#endif

// A console has no signals, and Eden no flags
#if defined(__SWITCH__) || defined(__3DS__) || defined(__vita__)
#undef MSG_NOSIGNAL
#endif
#ifndef MSG_NOSIGNAL
#define MSG_NOSIGNAL 0
#endif

mbedtls_ms_time_t mbedtls_ms_time(void) { return now_ms(); }

int mbedtls_hardware_poll(void *data, unsigned char *to, size_t size, size_t *made)
{
    *made = 0;
    if (!chance(to, (int)size))
        return MBEDTLS_ERR_ENTROPY_SOURCE_FAILED;
    *made = size;
    return 0;
}

// --- bytes on their way ---

typedef struct
{
    uint8_t *bytes;
    int from, size, room;
} Pile;

static bool pile_add(Pile *pile, const uint8_t *bytes, int size)
{
    if (pile->from + pile->size + size > pile->room)
    {
        if (pile->size)
            memmove(pile->bytes, pile->bytes + pile->from, pile->size);
        pile->from = 0;
        if (pile->size + size > pile->room)
        {
            int room = pile->room ? pile->room : CHUNK;
            while (room < pile->size + size)
                room *= 2;
            uint8_t *more = realloc(pile->bytes, room);
            if (!more)
                return false;
            pile->bytes = more;
            pile->room = room;
        }
    }
    memcpy(pile->bytes + pile->from + pile->size, bytes, size);
    pile->size += size;
    return true;
}

static int pile_take(Pile *pile, uint8_t *to, int size)
{
    int many = size < pile->size ? size : pile->size;
    if (many <= 0)
        return 0;
    memcpy(to, pile->bytes + pile->from, many);
    pile->from += many;
    pile->size -= many;
    if (!pile->size)
    {
        // What was large once does not stay so: a 3DS has little
        pile->from = 0;
        if (pile->room > 4 * CHUNK)
        {
            free(pile->bytes);
            pile->bytes = NULL;
            pile->room = 0;
        }
    }
    return many;
}

static void pile_drop(Pile *pile)
{
    if (pile->bytes)
        mbedtls_platform_zeroize(pile->bytes, pile->room);  // a password was in there, or a token
    free(pile->bytes);
    memset(pile, 0, sizeof *pile);
}

// --- the connections ---

enum { FREE, NEW, CONNECTING, SHAKING, RUNNING, OVER };

typedef struct
{
    // Under the lock
    int id, state, error, detail;
    bool closing;
    Pile in, out;
    // Of the thread alone, once it is NEW
    int step, port, socket;
    bool secure, has_ssl;
    char host[128];
    int64_t since, closing_since;
    mbedtls_ssl_context ssl;
    uint8_t chunk[CHUNK];   // read, or on its way out
    int chunk_size, chunk_at;
} Wire;

static Wire s_wires[MOST];
static Lock s_lock;
static bool s_started, s_stop;
static int s_last;
static mbedtls_entropy_context s_entropy;
static mbedtls_ctr_drbg_context s_chance;
static mbedtls_x509_crt s_roots;
static mbedtls_ssl_config s_config;

// The addresses found, and how a server was last proved: for the next connection to it
static struct { char host[128]; int port; struct in_addr address; int64_t until; bool has_session; mbedtls_ssl_session session; } s_known[4];

static int known(const char *host, int port)
{
    for (int i = 0; i < 4; i++)
        if (s_known[i].port == port && !strcmp(s_known[i].host, host))
            return i;
    return -1;
}

static bool find(Wire *wire, struct in_addr *address)
{
    int at = known(wire->host, wire->port);
    if (at >= 0 && s_known[at].until > now_ms())
    {
        *address = s_known[at].address;
        return true;
    }
    struct addrinfo hints = { .ai_family = AF_INET, .ai_socktype = SOCK_STREAM }, *found = NULL;
    int said = getaddrinfo(wire->host, NULL, &hints, &found);
    if (said || !found)
    {
        wire->detail = said;
        return false;
    }
    *address = ((struct sockaddr_in *)found->ai_addr)->sin_addr;
    freeaddrinfo(found);
    if (at < 0)
    {
        at = 0;
        for (int i = 1; i < 4; i++)
            if (s_known[i].until < s_known[at].until)
                at = i;
        if (s_known[at].has_session)
            mbedtls_ssl_session_free(&s_known[at].session);
        s_known[at].has_session = false;
        strcpy(s_known[at].host, wire->host);
        s_known[at].port = wire->port;
    }
    s_known[at].address = *address;
    s_known[at].until = now_ms() + ADDRESS_MS;
    return true;
}

static int from_socket(void *with, unsigned char *to, size_t size)
{
    int many = recv(((Wire *)with)->socket, to, size, 0);
    if (many >= 0)
        return many;
    return errno == EAGAIN || errno == EWOULDBLOCK || errno == EINTR ? MBEDTLS_ERR_SSL_WANT_READ : MBEDTLS_ERR_SSL_INTERNAL_ERROR;
}

static int to_socket(void *with, const unsigned char *from, size_t size)
{
    int many = send(((Wire *)with)->socket, from, size, MSG_NOSIGNAL);
    if (many >= 0)
        return many;
    return errno == EAGAIN || errno == EWOULDBLOCK || errno == EINTR ? MBEDTLS_ERR_SSL_WANT_WRITE : MBEDTLS_ERR_SSL_INTERNAL_ERROR;
}

// A 3DS keeps the time of day of its owner and does not know their zone, and a certificate may be an hour old
static int look(void *with, mbedtls_x509_crt *one, int depth, uint32_t *wrong)
{
    if (*wrong & MBEDTLS_X509_BADCERT_FUTURE)
    {
        time_t later = time(NULL) + CLOCK_SLACK;
        struct tm t;
        gmtime_r(&later, &t);
        mbedtls_x509_time when = { t.tm_year + 1900, t.tm_mon + 1, t.tm_mday, t.tm_hour, t.tm_min, t.tm_sec };
        if (mbedtls_x509_time_cmp(&one->valid_from, &when) <= 0)
            *wrong &= ~MBEDTLS_X509_BADCERT_FUTURE;
    }
    return 0;
}

static void tell(Wire *wire, int state, int error, int detail)
{
    lock_take(&s_lock);
    wire->state = state;
    wire->error = error;
    wire->detail = detail;
    lock_give(&s_lock);
}

static void hang_up(Wire *wire)
{
    if (wire->has_ssl)
        mbedtls_ssl_free(&wire->ssl);
    wire->has_ssl = false;
    if (wire->socket >= 0)
        close(wire->socket);
    wire->socket = -1;
    mbedtls_platform_zeroize(wire->chunk, sizeof wire->chunk);
    wire->step = OVER;
}

static bool fail(Wire *wire, int error, int detail)
{
    tell(wire, WIRE_FAILED, error, detail);
    hang_up(wire);
    return true;
}

static bool begin(Wire *wire)
{
    struct in_addr address;
    if (!find(wire, &address))
        return fail(wire, WIRE_NO_NETWORK, wire->detail);
    wire->socket = socket(AF_INET, SOCK_STREAM, 0);
    if (wire->socket < 0)
        return fail(wire, WIRE_NO_NETWORK, errno);
    int flags = fcntl(wire->socket, F_GETFL, 0);
    if (fcntl(wire->socket, F_SETFL, (flags < 0 ? 0 : flags) | O_NONBLOCK) < 0)
        return fail(wire, WIRE_NO_NETWORK, errno);
    struct sockaddr_in to = { .sin_family = AF_INET, .sin_port = htons(wire->port), .sin_addr = address };
    if (connect(wire->socket, (struct sockaddr *)&to, sizeof to) < 0 && errno != EINPROGRESS && errno != EAGAIN && errno != EWOULDBLOCK)
        return fail(wire, WIRE_NO_NETWORK, errno);
    wire->step = CONNECTING;
    return true;
}

static bool connected(Wire *wire)
{
    fd_set writes, wrongs;
    FD_ZERO(&writes);
    FD_ZERO(&wrongs);
    FD_SET(wire->socket, &writes);
    FD_SET(wire->socket, &wrongs);
    struct timeval none = { 0, 0 };
    if (select(wire->socket + 1, NULL, &writes, &wrongs, &none) <= 0)
        return false;
    int wrong = 0;
    socklen_t size = sizeof wrong;
    if (getsockopt(wire->socket, SOL_SOCKET, SO_ERROR, &wrong, &size) == 0 && wrong)
    {
        // It may have moved: its name is asked again
        int at = known(wire->host, wire->port);
        if (at >= 0)
            s_known[at].until = 0;
        return fail(wire, WIRE_NO_NETWORK, wrong);
    }
    int yes = 1;
    setsockopt(wire->socket, IPPROTO_TCP, TCP_NODELAY, &yes, sizeof yes);
    if (!wire->secure)
    {
        wire->step = RUNNING;
        tell(wire, WIRE_OPEN, 0, 0);
        return true;
    }
    mbedtls_ssl_init(&wire->ssl);
    wire->has_ssl = true;
    int said = mbedtls_ssl_setup(&wire->ssl, &s_config);
    if (!said)
        said = mbedtls_ssl_set_hostname(&wire->ssl, wire->host);
    if (said)
        return fail(wire, WIRE_NO_MEMORY, said);
    mbedtls_ssl_set_bio(&wire->ssl, wire, to_socket, from_socket, NULL);
    int at = known(wire->host, wire->port);
    if (at >= 0 && s_known[at].has_session)
        mbedtls_ssl_set_session(&wire->ssl, &s_known[at].session);
    wire->step = SHAKING;
    return true;
}

static bool shake(Wire *wire)
{
    int said = mbedtls_ssl_handshake(&wire->ssl);
    if (said == MBEDTLS_ERR_SSL_WANT_READ || said == MBEDTLS_ERR_SSL_WANT_WRITE)
        return false;
    int at = known(wire->host, wire->port);
    if (said)
    {
        if (at >= 0 && s_known[at].has_session)
        {
            mbedtls_ssl_session_free(&s_known[at].session);
            s_known[at].has_session = false;
        }
        if (said != MBEDTLS_ERR_X509_CERT_VERIFY_FAILED)
            return fail(wire, said == MBEDTLS_ERR_SSL_ALLOC_FAILED || said == MBEDTLS_ERR_X509_ALLOC_FAILED ? WIRE_NO_MEMORY : WIRE_BROKEN, said);
        uint32_t wrong = mbedtls_ssl_get_verify_result(&wire->ssl);
        bool clock = !(wrong & ~(uint32_t)(MBEDTLS_X509_BADCERT_FUTURE | MBEDTLS_X509_BADCERT_EXPIRED));
        return fail(wire, clock ? WIRE_CLOCK : WIRE_NOT_TRUSTED, (int)wrong);
    }
    if (at >= 0)
    {
        if (s_known[at].has_session)
            mbedtls_ssl_session_free(&s_known[at].session);
        mbedtls_ssl_session_init(&s_known[at].session);
        s_known[at].has_session = mbedtls_ssl_get_session(&wire->ssl, &s_known[at].session) == 0;
    }
    wire->step = RUNNING;
    tell(wire, WIRE_OPEN, 0, 0);
    return true;
}

static bool wants_more(int said) { return said == MBEDTLS_ERR_SSL_WANT_READ || said == MBEDTLS_ERR_SSL_WANT_WRITE; }

static bool run_out(Wire *wire, bool *over)
{
    if (wire->chunk_at == wire->chunk_size)
    {
        lock_take(&s_lock);
        wire->chunk_size = pile_take(&wire->out, wire->chunk, CHUNK);
        lock_give(&s_lock);
        wire->chunk_at = 0;
        if (!wire->chunk_size)
            return false;
    }
    int said = wire->secure ? mbedtls_ssl_write(&wire->ssl, wire->chunk + wire->chunk_at, wire->chunk_size - wire->chunk_at)
                            : to_socket(wire, wire->chunk + wire->chunk_at, wire->chunk_size - wire->chunk_at);
    if (wants_more(said))
        return false;
    if (said < 0)
    {
        *over = true;
        return fail(wire, WIRE_BROKEN, said);
    }
    wire->chunk_at += said;
    return true;
}

static bool run_in(Wire *wire)
{
    static uint8_t came[CHUNK];     // of the one thread
    lock_take(&s_lock);
    bool full = wire->in.size > MOST_UNREAD;
    lock_give(&s_lock);
    if (full)
        return false;
    int said = wire->secure ? mbedtls_ssl_read(&wire->ssl, came, CHUNK) : from_socket(wire, came, CHUNK);
    if (wants_more(said))
        return false;
    if (said == 0 || said == MBEDTLS_ERR_SSL_PEER_CLOSE_NOTIFY)
    {
        tell(wire, WIRE_ENDED, 0, 0);
        hang_up(wire);
        return true;
    }
    if (said < 0)
        return fail(wire, WIRE_BROKEN, said);
    lock_take(&s_lock);
    bool kept = pile_add(&wire->in, came, said);
    lock_give(&s_lock);
    return kept ? true : fail(wire, WIRE_NO_MEMORY, 0);
}

// Goes on with one connection as far as it can without a wait. Whether it did anything
static bool turn(Wire *wire)
{
    lock_take(&s_lock);
    bool closing = wire->closing;
    int step = wire->step;
    lock_give(&s_lock);
    if (step == FREE)
        return false;
    if (closing)
    {
        if (!wire->closing_since)
            wire->closing_since = now_ms();
        bool over = false;
        if (step == RUNNING && now_ms() - wire->closing_since < CLOSING_MS)
        {
            if (run_out(wire, &over))
                return true;
            lock_take(&s_lock);
            bool more = wire->out.size || wire->chunk_at < wire->chunk_size;
            lock_give(&s_lock);
            if (more)
                return false;
            if (wire->secure)
                mbedtls_ssl_close_notify(&wire->ssl);
        }
        hang_up(wire);
        lock_take(&s_lock);
        pile_drop(&wire->in);
        pile_drop(&wire->out);
        wire->step = FREE;
        lock_give(&s_lock);
        return true;
    }
    if (step != RUNNING && step != OVER && now_ms() - wire->since > OPENING_MS)
        return fail(wire, WIRE_NO_NETWORK, 0);
    switch (step)
    {
        case NEW: return begin(wire);
        case CONNECTING: return connected(wire);
        case SHAKING: return shake(wire);
        case RUNNING:
        {
            bool over = false, sent = run_out(wire, &over);
            return over ? true : run_in(wire) || sent;
        }
        default: return false;
    }
}

static void work(void *with)
{
    int wait = 1;
    while (true)
    {
        lock_take(&s_lock);
        bool stop = s_stop;
        lock_give(&s_lock);
        if (stop)
            return;
        bool busy = false;
        for (int i = 0; i < MOST; i++)
            busy |= turn(&s_wires[i]);
        // Often while something happens, and less and less while nothing does
        wait = busy ? 1 : wait < 12 ? wait + 1 : 12;
        if (!busy)
            rest(wait);
    }
}

// --- what the game calls ---

int wire_start(const uint8_t *roots, int size)
{
    if (s_started)
        return 0;
    lock_make(&s_lock);
    int said = network_begin();
    if (said)
        return said;
    mbedtls_entropy_init(&s_entropy);
    mbedtls_ctr_drbg_init(&s_chance);
    mbedtls_x509_crt_init(&s_roots);
    mbedtls_ssl_config_init(&s_config);
    said = mbedtls_ctr_drbg_seed(&s_chance, mbedtls_entropy_func, &s_entropy, (const unsigned char *)"village", 7);
    if (!said)
        said = mbedtls_x509_crt_parse(&s_roots, roots, size);
    if (!said)
        said = mbedtls_ssl_config_defaults(&s_config, MBEDTLS_SSL_IS_CLIENT, MBEDTLS_SSL_TRANSPORT_STREAM, MBEDTLS_SSL_PRESET_DEFAULT);
    if (said)
        return said;
    mbedtls_ssl_conf_rng(&s_config, mbedtls_ctr_drbg_random, &s_chance);
    mbedtls_ssl_conf_authmode(&s_config, MBEDTLS_SSL_VERIFY_REQUIRED);
    mbedtls_ssl_conf_ca_chain(&s_config, &s_roots, NULL);
    mbedtls_ssl_conf_verify(&s_config, look, NULL);
    mbedtls_ssl_conf_session_tickets(&s_config, MBEDTLS_SSL_SESSION_TICKETS_ENABLED);
    for (int i = 0; i < MOST; i++)
        s_wires[i].socket = -1;
    s_stop = false;
    said = thread_begin();
    s_started = !said;
    return said;
}

void wire_stop(void)
{
    if (!s_started)
        return;
    // What was given to it leaves first, if it can at once
    bool left = true;
    for (int waited = 0; left && waited < STOPPING_MS; waited += 10)
    {
        left = false;
        lock_take(&s_lock);
        for (int i = 0; i < MOST; i++)
        {
            s_wires[i].closing = true;
            left |= s_wires[i].step != FREE;
        }
        lock_give(&s_lock);
        rest(10);
    }
    lock_take(&s_lock);
    s_stop = true;
    lock_give(&s_lock);
    thread_wait();
    for (int i = 0; i < MOST; i++)
    {
        hang_up(&s_wires[i]);
        pile_drop(&s_wires[i].in);
        pile_drop(&s_wires[i].out);
        s_wires[i].step = FREE;
    }
    network_end();
    s_started = false;
}

// Under the lock
static Wire *wire_of(int id)
{
    for (int i = 0; i < MOST; i++)
        if (s_wires[i].id == id && s_wires[i].step != FREE && !s_wires[i].closing)
            return &s_wires[i];
    return NULL;
}

int wire_open(const char *host, int port, int secure)
{
    if (!s_started || strlen(host) >= sizeof s_wires[0].host)
        return -1;
    int id = -1;
    lock_take(&s_lock);
    for (int i = 0; i < MOST; i++)
    {
        Wire *wire = &s_wires[i];
        if (wire->step != FREE)
            continue;
        wire->id = id = ++s_last;
        wire->state = WIRE_OPENING;
        wire->error = wire->detail = 0;
        wire->closing = false;
        wire->closing_since = 0;
        wire->chunk_size = wire->chunk_at = 0;
        strcpy(wire->host, host);
        wire->port = port;
        wire->secure = secure;
        wire->since = now_ms();
        wire->step = NEW;
        break;
    }
    lock_give(&s_lock);
    return id;
}

#define ASK(what, otherwise) \
    lock_take(&s_lock); \
    Wire *wire = wire_of(id); \
    int said = wire ? (what) : (otherwise); \
    lock_give(&s_lock); \
    return said

int wire_state(int id) { if (!s_started) return WIRE_FAILED; ASK(wire->state, WIRE_FAILED); }
int wire_error(int id) { if (!s_started) return WIRE_NO_NETWORK; ASK(wire->error, WIRE_BROKEN); }
int wire_detail(int id) { if (!s_started) return 0; ASK(wire->detail, 0); }
int wire_read(int id, uint8_t *to, int size) { if (!s_started) return 0; ASK(pile_take(&wire->in, to, size), 0); }

int wire_send(int id, const uint8_t *bytes, int size)
{
    if (!s_started)
        return 0;
    ASK(wire->state <= WIRE_OPEN && size >= 0 && size <= MOST_UNSENT - wire->out.size && pile_add(&wire->out, bytes, size), 0);
}

void wire_close(int id)
{
    if (!s_started)
        return;
    lock_take(&s_lock);
    Wire *wire = wire_of(id);
    if (wire)
        wire->closing = true;
    lock_give(&s_lock);
}

int wire_random(uint8_t *to, int size) { return s_started && chance(to, size); }

void wire_accept(const uint8_t *key, int size, uint8_t *to)
{
    mbedtls_sha1_context sum;
    mbedtls_sha1_init(&sum);
    mbedtls_sha1_starts(&sum);
    mbedtls_sha1_update(&sum, key, size);
    mbedtls_sha1_update(&sum, (const uint8_t *)"258EAFA5-E914-47DA-95CA-C5AB0DC85B11", 36);
    mbedtls_sha1_finish(&sum, to);
    mbedtls_sha1_free(&sum);
}
