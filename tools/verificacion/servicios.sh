# Los 10 servicios de Musa: proyecto (relativo a src/), perfil de launchSettings y URL de salud.
# Lo comparten levantar.sh, detener.sh y flujos.sh: agregar un servicio es agregar una línea aquí.
SERVICIOS=(
  "Services/Products/Musa.Services.Products.Api.Write|https://localhost:60320"
  "Services/Products/Musa.Services.Products.Api.Read|https://localhost:60321"
  "Services/Products/Musa.Services.Products.Consumer|https://localhost:60322"
  "Services/Orders/Musa.Services.Orders|https://localhost:60220"
  "Services/Orders/Musa.Services.Orders.Consumer|https://localhost:7225"
  "Services/Subscriptions/Musa.Services.Subscriptions|https://localhost:60420"
  "Services/Subscriptions/Musa.Services.Subscriptions.Consumer|https://localhost:7073"
  "Services/Emails/Musa.Services.Emails|https://localhost:60120"
  "Api/Public/Musa.API.Public|https://localhost:7283"
  "Api/Private/Musa.API.Private|https://localhost:7022"
  "Services/Catalog/Musa.Services.Catalog.Api.Write|https://localhost:60330"
  "Services/Catalog/Musa.Services.Catalog.Api.Read|https://localhost:60332"
  "Services/Customers/Musa.Services.Customers|https://localhost:60340"
  "Services/Sales/Musa.Services.Sales|https://localhost:60350"
)
RAIZ="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
LOGS="$RAIZ/tools/local-development/logs"      # ignorado por git (.gitignore: [Ll]ogs/)
