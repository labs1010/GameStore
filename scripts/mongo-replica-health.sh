#!/bin/bash
set -euo pipefail
# Direct localhost connection works before initiation. Only initiate once;
# existing configurations are never forcibly reconfigured or reset.
exec mongosh 'mongodb://127.0.0.1:27017/admin?directConnection=true' --quiet \
  -u "$MONGO_INITDB_ROOT_USERNAME" -p "$MONGO_INITDB_ROOT_PASSWORD" --authenticationDatabase admin --eval '
  try { rs.status(); } catch (e) {
    if (e.code !== 94 && e.codeName !== "NotYetInitialized") quit(1);
    const result = rs.initiate({_id:"rs0",members:[{_id:0,host:"localhost:27017"}]});
    if (!result.ok && result.code !== 23) quit(1);
  }
  const hello = db.adminCommand({hello:1});
  quit(hello.setName === "rs0" && hello.isWritablePrimary ? 0 : 1);'
