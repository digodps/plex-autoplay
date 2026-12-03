#!/usr/bin/env bash
set -euo pipefail

# ============================================================================
# deploy.sh — Build e deploy local direto para ZimaOS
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
CONTAINER="plex-autoplay"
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
echo " 🚀 Plex Autoplay — Deploy Local"
echo "============================================"
echo "  Servidor:   $SERVER"
echo "  Container:  $CONTAINER"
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

# 3. (Opcional) Reiniciar container
if $NO_RESTART; then
  echo ""
  echo "⏭️  Pulado: --no-restart definido"
  echo ""
  echo "Deploy concluído. Para reiniciar manualmente:"
  echo "  ssh $SERVER 'docker stop $CONTAINER && docker rm $CONTAINER'"
  echo "  docker run -d ..."
  exit 0
fi

echo ""
echo "🔄 3. Reiniciando container..."

# Parar e remover container antigo
ssh_cmd "docker stop $CONTAINER 2>/dev/null; docker rm -f $CONTAINER 2>/dev/null; echo 'STOPPED'"
sleep 2

# Executar novo container
ssh_cmd "
docker run -d \
  --name $CONTAINER \
  -p 8080:80 \
  --restart unless-stopped \
  -e MEDIA_ROOTS=/mnt/media \
  -e SQLITE_CONNECTION_STRING='Data Source=/data/app.db' \
  -e APP_CONFIG_PATH=/data/app-config.json \
  -e LOG_LEVEL=Information \
  -e ASPNETCORE_URLS=http://+:80 \
  -e CORS_ORIGINS='http://localhost:8080,http://localhost:5173' \
  -e CSP_ALLOWED_CONNECT_HOSTS='' \
  -v plex_autoplay_data:/data \
  -v /media/Dados/Medias:/mnt/media:ro \
  $IMAGE_NAME:$TAG
"

echo ""
echo "⏳ Aguardando container iniciar..."
sleep 8

# 4. Verificar
echo ""
echo "🔍 4. Verificando status..."

CONTAINER_STATUS=$(ssh_cmd "docker ps --format '{{.Names}} {{.Status}}' | grep $CONTAINER" || echo "NOT FOUND")
echo "  Container: $CONTAINER_STATUS"

echo ""
echo "📋 Últimos logs:"
ssh_cmd "docker logs $CONTAINER --tail 10 2>&1 | grep -v WARNING"

echo ""
echo "============================================"
echo " ✅ Deploy concluído com sucesso!"
echo "  Imagem: $IMAGE_NAME:$TAG"
echo "  URL:    http://192.168.18.3:8080"
echo "============================================"
echo ""
echo "Próximos passos:"
echo "  1. Acessar http://192.168.18.3:8080"
echo "  2. Login: admin / @Admin123"
echo "  3. Configurar Plex Token (se necessário)"
echo "  4. Disparar sync: POST /api/sync/run"
echo ""
