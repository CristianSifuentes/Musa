# Los 10 servicios de Scattered: proyecto (relativo a src/), perfil de launchSettings y URL de salud.
# Lo comparten levantar.sh, detener.sh y flujos.sh: agregar un servicio es agregar una línea aquí.
SERVICIOS=(
  "Services/Products/Scattered.Services.Products.Api.Write|https://localhost:60320"
  "Services/Products/Scattered.Services.Products.Api.Read|https://localhost:60321"
  "Services/Products/Scattered.Services.Products.Consumer|https://localhost:60322"
  "Services/Orders/Scattered.Services.Orders|https://localhost:60220"
  "Services/Orders/Scattered.Services.Orders.Consumer|https://localhost:7225"
  "Services/Subscriptions/Scattered.Services.Subscriptions|https://localhost:60420"
  "Services/Subscriptions/Scattered.Services.Subscriptions.Consumer|https://localhost:7073"
  "Services/Emails/Scattered.Services.Emails|https://localhost:60120"
  "Api/Public/Scattered.API.Public|https://localhost:7283"
  "Api/Private/Scattered.API.Private|https://localhost:7022"
  "Services/Catalog/Scattered.Services.Catalog|https://localhost:60330"
  "Services/Customers/Scattered.Services.Customers|https://localhost:60340"
  "Services/Sales/Scattered.Services.Sales|https://localhost:60350"
)
RAIZ="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
LOGS="$RAIZ/tools/local-development/logs"      # ignorado por git (.gitignore: [Ll]ogs/)
