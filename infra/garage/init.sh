#!/bin/sh
# Run AFTER docker compose up:  sh docker/garage/init.sh
# Idempotent — safe to run multiple times.
# Note: wait_healthy in dev.sh already guarantees garage is ready before this runs.

CONTAINER="${GARAGE_CONTAINER:-syrinxia-garage}"

ZONE="${GARAGE_ZONE:-dc1}"
CAPACITY="${GARAGE_CAPACITY:-1G}"
BUCKET="${S3_BUCKET:-syrinxia}"
KEY_NAME="${GARAGE_KEY_NAME:-syrinxia-dev}"

garage() { docker exec "${CONTAINER}" /garage "$@" < /dev/null; }

# 1. Assign layout
NODE_ID=$(garage node id -q 2>/dev/null | head -1 | cut -d'@' -f1)
echo "==> Node ID: ${NODE_ID}"

echo "==> Assigning layout (zone=${ZONE}, capacity=${CAPACITY})..."
garage layout assign -z "${ZONE}" -c "${CAPACITY}" "${NODE_ID}" 2>&1 || true

STAGED_VERSION=$(garage layout show 2>/dev/null | grep -o 'version [0-9]*' | tail -1 | grep -o '[0-9]*' || true)
if [ -n "${STAGED_VERSION}" ]; then
  echo "==> Applying layout (version ${STAGED_VERSION})..."
  garage layout apply --version "${STAGED_VERSION}" || true
else
  echo "==> Layout already applied, skipping."
fi

# 2. Create key (reuse existing if already present)
EXISTING_KEY_ID=$(garage key list 2>/dev/null | awk -v name="${KEY_NAME}" '$3 == name {print $1; exit}')
if [ -n "${EXISTING_KEY_ID}" ]; then
  echo "==> Reusing existing key: ${EXISTING_KEY_ID}"
  KEY_ID="${EXISTING_KEY_ID}"
else
  echo "==> Creating key '${KEY_NAME}'..."
  garage key create "${KEY_NAME}" 2>/dev/null || true
  KEY_ID=$(garage key list 2>/dev/null | awk -v name="${KEY_NAME}" '$3 == name {print $1; exit}')
fi

# 3. Create bucket
echo "==> Creating bucket '${BUCKET}'..."
garage bucket create "${BUCKET}" 2>/dev/null || echo "    (bucket may already exist)"

# 4. Grant access to the specific key ID
echo "==> Granting full access to key ${KEY_ID}..."
garage bucket allow --read --write --owner "${BUCKET}" --key "${KEY_ID}" 2>/dev/null || true

# 5. Print credentials
echo ""
echo "==> Done! Credentials for .env:"
garage key info --show-secret "${KEY_ID}" 2>/dev/null | grep -E "Key ID|Secret key" || true
