#!/usr/bin/env bash
# Deja un Linux recién creado listo para levantar.sh: las herramientas que usan los scripts y el certificado de desarrollo de
# .NET, en el que los servicios tienen que confiar para hablarse por https. Lo usan Codespaces y el ensayo de GitHub Actions.
set -euo pipefail
falta=(); for c in lsof jq curl openssl; do command -v $c >/dev/null || falta+=($c); done
command -v pgrep >/dev/null || falta+=(procps)
python3 -c 'import concurrent.futures' 2>/dev/null || falta+=(python3)   # la imagen trae un Python recortado, y compras.py necesita el entero
[ ${#falta[@]} -eq 0 ] || { sudo apt-get update -qq; sudo apt-get install -y -qq "${falta[@]}"; }
# Los puertos de Musa caen en el rango que Linux usa para conexiones salientes: sin reservarlos, una puede quitarle el suyo a un
# servicio («address already in use»), y solo a veces. Se pierde al reiniciar; demo.sh lo repite cada vez.
sudo sysctl -q -w net.ipv4.ip_local_reserved_ports=60120-60420 || { echo "✗ No se pudieron reservar los puertos"; exit 1; }
dotnet dev-certs https >/dev/null 2>&1 || true
dotnet dev-certs https --trust >/dev/null 2>&1 || true   # en Linux avisa de lo que no pudo tocar y sale con error; basta la carpeta
[ -n "$(ls -A "$HOME/.aspnet/dev-certs/trust" 2>/dev/null)" ] || { echo "✗ .NET no dejó su certificado de confianza"; exit 1; }
# Docker dentro de la máquina: su instalador elige iptables antiguo, y donde el núcleo ya no lo trae Docker no arranca. Se
# pasa al actual y se vuelve a arrancar. El cambio se queda en la máquina: al apagarla y encenderla, sigue.
if [ -x /usr/local/share/docker-init.sh ]; then
  responde() { for _ in $(seq 1 "$1"); do docker info >/dev/null 2>&1 && return 0; sleep 2; done; return 1; }
  responde 15 || {
    echo "Docker no arrancó con iptables antiguo: se pasa a nft."
    sudo update-alternatives --set iptables /usr/sbin/iptables-nft; sudo update-alternatives --set ip6tables /usr/sbin/ip6tables-nft
    sudo pkill dockerd || true; sudo pkill containerd || true; sleep 2; sudo rm -f /var/run/docker.pid /run/docker.pid /var/run/docker/containerd/containerd.pid
    sudo sh -c 'nohup dockerd > /tmp/dockerd.log 2>&1 &'
    responde 30 || { echo "✗ Docker no arranca:"; sudo tail -5 /tmp/dockerd.log; exit 1; }
  }
  echo "Docker en marcha."
fi
echo "Linux listo para levantar Musa."
