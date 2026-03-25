# MetrumCopilotChartSkillComplete

Pacote completo para publicar uma skill de gráficos no Teams/Copilot usando C# e um servidor MCP já existente.

## Conteúdo

- `src/MetrumCopilotChartSkill`: API ASP.NET Core .NET 8 da skill/plugin.
- `teams-app-package`: pacote para sideload no Teams contendo:
  - `manifest.json`
  - `declarativeAgent.json`
  - `plugin.json`
  - `color.png`
  - `outline.png`

## O que a API faz

- chama `quantity_list` para resolver a grandeza e o `QuantityID`
- chama `quantity_values` em modo `history` ou `ranking`
- gera um gráfico real em SVG pela própria API
- serve `plugin.json` e `openapi.json`
- retorna JSON com `imageUrl`, que o plugin usa em Adaptive Card

## Endpoints

- `GET /api/charts/ranking`
- `GET /api/charts/history`
- `GET /api/charts/render`
- `GET /manifest/plugin.json`
- `GET /manifest/openapi.json`

## O que ajustar antes de publicar

1. Troque os domínios `https://skill.memt.com.br` e `https://mcpserver.memt.com.br` pelos seus domínios reais.
2. Se seu MCP exigir cabeçalhos extras, adicione em `Services/McpHttpClient.cs`.
3. Revise o `id` do app em `teams-app-package/manifest.json` se quiser usar outro App ID.
4. Publique a API e depois compacte somente o conteúdo da pasta `teams-app-package` em um ZIP para sideload no Teams.
5. Se qualquer segredo já foi exposto anteriormente, gere um novo antes de publicar.

## Observação importante sobre gráfico

Este projeto evita gráfico fake em markdown. O gráfico é gerado como imagem SVG real no endpoint `/api/charts/render`, e o plugin mostra essa imagem via Adaptive Card.
