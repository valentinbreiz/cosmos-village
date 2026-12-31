// steps OUT MARKS PROGRAM...: runs a program, one instruction at a time from its first SIGUSR1 to the second, from the third to
// the fourth, and so on up to MARKS. Writes in OUT how many times each address was run, then the map of the program's memory.
// Its other threads run as they would.
#include <signal.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/ptrace.h>
#include <sys/user.h>
#include <sys/wait.h>
#include <unistd.h>

#define ROOM (1 << 22)
static struct { uint64_t address, count; } seen[ROOM];

static void count(uint64_t address)
{
    uint32_t at = (uint32_t)((address * 0x9e3779b97f4a7c15ull) >> 42);
    while (seen[at].address != 0 && seen[at].address != address) {
        at = (at + 1) % ROOM;
    }
    seen[at].address = address;
    seen[at].count++;
}

int main(int argc, char **argv)
{
    if (argc < 4) {
        return 2;
    }
    pid_t child = fork();
    if (child == 0) {
        ptrace(PTRACE_TRACEME, 0, 0, 0);
        execvp(argv[3], argv + 3);
        _exit(127);
    }

    FILE *out = fopen(argv[1], "w");
    int status, marks = 0, last = atoi(argv[2]), pass = 0;
    if (!out || waitpid(child, &status, __WALL) != child) {
        return 1;
    }
    while (marks < last) {
        if (ptrace(marks % 2 ? PTRACE_SINGLESTEP : PTRACE_CONT, child, 0, pass) != 0 || waitpid(child, &status, __WALL) != child || !WIFSTOPPED(status)) {
            fprintf(stderr, "the program stopped before its last mark\n");
            return 1;
        }
        pass = 0;
        int signal = WSTOPSIG(status);
        if (signal == SIGUSR1) {
            marks++;
            // A step can stop on the signal alone
        } else if (signal != SIGTRAP) {
            pass = signal;
        } else if (marks % 2) {
            struct user_regs_struct registers;
            ptrace(PTRACE_GETREGS, child, 0, &registers);
            count(registers.rip);
        }
    }

    for (int i = 0; i < ROOM; i++) {
        if (seen[i].address != 0) {
            fprintf(out, "%lx %lu\n", seen[i].address, seen[i].count);
        }
    }
    char path[64], line[4096];
    snprintf(path, sizeof path, "/proc/%d/maps", child);
    FILE *maps = fopen(path, "r");
    fprintf(out, "maps\n");
    while (maps && fgets(line, sizeof line, maps)) {
        fputs(line, out);
    }
    fprintf(out, "pid %d\n", child);
    fclose(out);
    ptrace(PTRACE_DETACH, child, 0, 0);
    waitpid(child, &status, __WALL);
    return 0;
}
