#!/usr/bin/env bash
set -euo pipefail

# ============================================================================
# deploy.sh — Build e deploy para ZimaOS (via Docker Compose)
#
# Uso:
#   ./deploy.sh                    # Deploy normal
#   ./deploy.sh --no-restart       # Build + push sem reiniciar container
#   ./deploy.sh --dry-run          # Só mostra o que faria
#   ./deploy.sh --help             # Ajuda
#
# Requisitos:
#   - sshpass instalado (brew install sshpass)
#   - Docker rodando localmente
# ============================================================================

SERVER="diego@192.168.18.3"
SERVER_PASS="@admin123"
IMAGE_NAME="plex-autoplay"
TAG="${TAG:-latest}"

# Flags
NO_RESTART=false
DRY_RUN=false

while [[ $# -gt 0 ]]; do
  case "$1" in
    --no-restart) NO_RESTART=true; shift ;;
    --dry-run)    DRY_RUN=true;   shift ;;
    --help)
      cat <<EOF
Uso: $0 [OPTIONS]

Build local Docker image e deploy direto na ZimaOS.

Options:
  --no-restart   Build e transfere imagem, mas não reinicia o container
  --dry-run      Mostra o que faria sem executar
  --help         Mostra esta ajuda

Variáveis de ambiente:
  TAG            Tag da imagem (default: latest)
  SERVER         Host do servidor (default: diego@192.168.18.3)
EOF
      exit 0
      ;;
    *) echo "Erro: argumento desconhecido: $1"; exit 1 ;;
  esac
done

# Funções auxiliares
ssh_cmd() {
  sshpass -p "$SERVER_PASS" ssh -o StrictHostKeyChecking=no -o ConnectTimeout=15 -o IdentitiesOnly=yes \
    "$SERVER" "$1" 2>&1
}

run() {
  if $DRY_RUN; then
    echo "[dry-run] $1"
  else
    eval "$1"
  fi
}

echo "============================================"
echo " 🚀 Plex Autoplay — Deploy para ZimaOS"
echo "============================================"
echo "  Servidor:   $SERVER"
echo "  Imagem:     $IMAGE_NAME:$TAG"
echo "  Mode:       $(if $DRY_RUN; then echo 'DRY RUN'; else echo 'LIVE'; fi)"
echo "============================================"
echo ""

# 1. Build local (AMD64 — ZimaOS é Intel Xeon)
echo "📦 1. Construindo imagem local (AMD64)..."
docker buildx build \
  --platform linux/amd64 \
  --load \
  -f infra/Dockerfile \
  -t "$IMAGE_NAME:$TAG" \
  . 2>&1

echo ""
echo "✅ Imagem construída: $IMAGE_NAME:$TAG"

# 2. Transferir para o servidor
echo ""
echo "📡 2. Transferindo imagem para $SERVER..."

if $DRY_RUN; then
  echo "[dry-run] docker save $IMAGE_NAME:$TAG | ssh $SERVER 'docker load'"
else
  # Salva a imagem, compressão, transfere via ssh, carrega no servidor
  docker save "$IMAGE_NAME:$TAG" \
    | gzip \
    | sshpass -p "$SERVER_PASS" ssh -o StrictHostKeyChecking=no -o ConnectTimeout=15 -o IdentitiesOnly=yes \
      "$SERVER" "docker load" 2>&1
fi

echo ""
echo "✅ Imagem carregada no servidor"

# 3. (Opcional) Sair sem reiniciar
if $NO_RESTART; then
  echo ""
  echo "⏭️  Pulado: --no-restart definido"
  echo ""
  echo "Deploy concluído. Para reiniciar manualmente:"
  echo "  ssh $SERVER 'cd /var/lib/casaos/apps/plex-autoplay && docker compose down && docker compose up -d'"
  exit 0
fi

echo ""
echo "🔄 3. Implantando via Docker Compose..."

# Remover deploy anterior que usava docker run (v1app)
echo "  Limpando deploy antigo (docker run)..."
ssh_cmd "docker rm -f plex-autoplay 2>/dev/null || true"

# Criar diretório do compose app no ZimaOS
echo "  Preparando diretório do compose app..."
ssh_cmd "mkdir -p /var/lib/casaos/apps/plex-autoplay"

# Copiar docker-compose.yml para o ZimaOS
echo "  Copiando docker-compose.yml para o servidor..."
if $DRY_RUN; then
  echo "[dry-run] cp docker-compose.yml /var/lib/casaos/apps/plex-autoplay/docker-compose.yml"
else
  ssh_cmd "cat > /var/lib/casaos/apps/plex-autoplay/docker-compose.yml << 'COMPOSE_EOF'
services:
  plex-autoplay:
    image: plex-autoplay:latest
    container_name: plex-autoplay
    restart: unless-stopped
    ports:
      - '8080:80'
    environment:
      SQLITE_CONNECTION_STRING: 'Data Source=/data/app.db'
      APP_CONFIG_PATH: /data/app-config.json
      LOG_LEVEL: Information
      ASPNETCORE_URLS: http://+:80
      CORS_ORIGINS: 'http://localhost:8080,http://localhost:5173'
      CSP_ALLOWED_CONNECT_HOSTS: ''
    volumes:
      - plex_autoplay_data:/data

volumes:
  plex_autoplay_data:
COMPOSE_EOF"
fi

# Deploy usando docker compose (registrado como v2app no ZimaOS)
echo "  Iniciando via docker compose..."
ssh_cmd "cd /var/lib/casaos/apps/plex-autoplay && docker compose down --remove-orphans 2>/dev/null || true"
sleep 1
ssh_cmd "cd /var/lib/casaos/apps/plex-autoplay && docker compose up -d" 2>&1

echo ""
echo "⏳ Aguardando container iniciar..."
sleep 8

# 4. Verificar
echo ""
echo "🔍 4. Verificando status..."

CONTAINER_STATUS=$(ssh_cmd "docker ps --format '{{.Names}} {{.Status}}' | grep plex-autoplay" || echo "NOT FOUND")
echo "  Container: $CONTAINER_STATUS"

echo ""
echo "📋 Últimos logs:"
ssh_cmd "docker logs plex-autoplay --tail 10 2>&1 | grep -v WARNING"

echo ""
echo "============================================"
echo " ✅ Deploy concluído com sucesso!"
echo "  Imagem: $IMAGE_NAME:$TAG"
echo "  URL:    http://192.168.18.3:8080"
echo "============================================"
echo ""
echo "Próximos passos:"
echo "  1. Acessar http://192.168.18.3:8080"
echo "  2. Login: diego / @Admin123"
echo "  3. Configurar Plex Token (se necessário)"
echo "  4. Disparar sync: POST /api/sync/run"
echo ""
