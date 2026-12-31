// The network of the village on a console: bytes to a server and back, encrypted, and never a wait for whoever calls.
#ifndef WIRE_H
#define WIRE_H

#include <stdint.h>

// What a connection is at
#define WIRE_OPENING 0
#define WIRE_OPEN 1
#define WIRE_ENDED 2    // the server closed it; what it sent before is still there to read
#define WIRE_FAILED 3   // wire_error says why

// Why one failed
#define WIRE_NO_NETWORK 1   // no network, no such name, nobody there, or no answer in time
#define WIRE_NOT_TRUSTED 2  // the server did not prove who it is
#define WIRE_CLOCK 3        // it may well have: this console's clock is wrong
#define WIRE_BROKEN 4       // it was cut
#define WIRE_NO_MEMORY 5

// Starts the network and its thread. `roots`: the certificates trusted, PEM, with its last zero counted. 0, or what the console said.
int wire_start(const uint8_t *roots, int size);
void wire_stop(void);

// A connection to come, or -1 when there are too many. `secure`: TLS. Without it is for a trial on one's own machine.
int wire_open(const char *host, int port, int secure);
int wire_state(int wire);
int wire_error(int wire);
// What mbedTLS, or the socket, said: for a log.
int wire_detail(int wire);
// Takes all of it, to be sent when it can be: 1. 0 when the connection is over, or holds too much already.
int wire_send(int wire, const uint8_t *bytes, int size);
// How many bytes it gave: 0 when none came since.
int wire_read(int wire, uint8_t *to, int size);
// Sends what it was given, then ends. The number is not to be used again.
void wire_close(int wire);

// Bytes nobody can guess: 1, or 0 when the console gives none.
int wire_random(uint8_t *to, int size);
// SHA-1 of a WebSocket's key and the letters every server adds to it, 20 bytes.
void wire_accept(const uint8_t *key, int size, uint8_t *to);

#endif
