#!/usr/bin/env bash
# lab.sh OPENSSL SITE_PORT HOME_PORT: puts a lab of the village on this PC (its site and its homeserver, over HTTP) within reach of
# the emulators, that have no network, over TLS: https://village.lab:9443, by a root of its own. Stays until it is stopped.
# Then, from consoles/: LAB=../out/lab switch/publish.sh, and LAB=out/lab scripts/run-eden.sh ... from above. That root is of the trial's
# package alone: publish again without LAB afterwards.
set -euo pipefail
here="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
lab="$(cd -- "$here/../.." && pwd)/out/lab"
openssl="$1"
mkdir -p "$lab"
cd "$lab"
if [[ ! -e roots.pem ]]; then
    "$openssl" req -x509 -newkey ec -pkeyopt ec_paramgen_curve:secp384r1 -nodes -keyout root.key -out roots.pem -subj "/CN=Lab of the village" -days 365 -addext keyUsage=critical,keyCertSign
    printf 'subjectAltName=DNS:village.lab,DNS:matrix.lab\nextendedKeyUsage=serverAuth\n' > ext
    "$openssl" req -new -newkey ec -pkeyopt ec_paramgen_curve:prime256v1 -nodes -keyout lab.key -out csr -subj /CN=village.lab
    "$openssl" x509 -req -in csr -CA roots.pem -CAkey root.key -CAcreateserial -days 300 -sha384 -extfile ext -out lab.pem
fi 2>/dev/null
echo "https://village.lab:9443/village/" > site.txt
printf '127.0.0.1 localhost village.lab matrix.lab\n' > hosts
printf 'site=localhost:%s\nhome=localhost:%s\n' "$2" "$3" > names
exec /usr/bin/python3 -I "$here/front.py" relay "$lab" "$2" "$3"
