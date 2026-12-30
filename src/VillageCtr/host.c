// Starts the village on a 3DS, and gives .NET the seven functions of files that
// the SDK of NativeAOT-LLVM leaves out.

#include <3ds.h>
#include <fcntl.h>
#include <string.h>
#include <sys/iosupport.h>
#include <unistd.h>

#define MIB (1024 * 1024)

// An old 3DS gives a program 64 MiB. The GPU reads the linear heap: 24 MiB of
// pictures. The GC takes what neither heap has.
unsigned int __stacksize__ = 256 * 1024;
u32 __ctru_heap_size = 4 * MIB;
u32 __ctru_linear_heap_size = 28 * MIB;

extern int village_run(void);

int main(void)
{
    static devoptab_t files;

#ifdef MEASURE
    // Azahar gives a .3dsx 96 MiB: takes what an old 3DS does not have
    u32 taken;
    s64 more = osGetMemRegionSize(MEMREGION_APPLICATION) - 64LL * MIB;
    if (more > 0 && R_FAILED(svcControlMemory(&taken, 0, 0, more, MEMOP_ALLOC_LINEAR, MEMPERM_READ | MEMPERM_WRITE)))
        return 3;
#endif
    osSetSpeedupEnable(true);
    if (R_FAILED(romfsInit()))
        return 2;

    // .NET takes a path for a full one when it begins with a slash
    files = *GetDeviceOpTab("romfs:");
    files.name = "/romfs";
    AddDevice(&files);

    int result = village_run();
    romfsExit();
    return result;
}

int32_t SystemNative_PWrite(intptr_t fd, const void *from, int32_t size, int64_t at)
{
    off_t before = lseek(fd, 0, SEEK_CUR);
    if (before < 0 || lseek(fd, at, SEEK_SET) < 0)
        return -1;
    int32_t written = write(fd, from, size);
    lseek(fd, before, SEEK_SET);
    return written;
}

int32_t SystemNative_WriteToNonblocking(intptr_t fd, const void *from, int32_t size)
{
    return write(fd, from, size);
}

int32_t SystemNative_FTruncate(intptr_t fd, int64_t size)
{
    return ftruncate(fd, size);
}

int32_t SystemNative_FSync(intptr_t fd)
{
    return fsync(fd);
}

// No other program has the file, and there is nothing to advise or to reserve
int32_t SystemNative_FileSystemSupportsLocking(intptr_t fd, int32_t lock, int32_t write)
{
    return 0;
}

int32_t SystemNative_PosixFAdvise(intptr_t fd, int64_t from, int64_t size, int32_t advice)
{
    return 0;
}

int32_t SystemNative_FAllocate(intptr_t fd, int64_t from, int64_t size)
{
    return 0;
}
