#!/bin/sh
set -eu
exec mongosh 'mongodb://127.0.0.1:27017/admin?directConnection=true' --quiet -u "$MONGO_INITDB_ROOT_USERNAME" -p "$MONGO_INITDB_ROOT_PASSWORD" --authenticationDatabase admin --file "$1"
