# 02/12/2026 — Legibilidade e cores do site público

- Ferramenta: Codex.
- Ramo: `feature/teams-workspace-model-5`; base `0625c25`.
- Pedido: corrigir tamanho das letras e cores estranhas no modo escuro, a partir de duas capturas da página pública.
- Estado: implementado, verificado e publicado; integração no ramo de destino continua separada.
- PR existente: https://github.com/Schoolgether-PAP/SchoolGether/pull/25.

## Causa e alterações

A largura pública já não estava limitada, mas o calendário conservava letras de 12px; navegação 15,04px e morada 14,4px, sem ajuste aos ecrãs 4K. No modo escuro os eventos mantinham fundos verde/lilás claros e as secções acumulavam roxo saturado. A faixa de explicação da pré-visualização herdava o limite de largura dos parágrafos.

- `src/Clients/SchoolGether.Web/Marketing/refinements.css`: base pública fluida de 1rem a 1,25rem, respeitando a preferência de texto do navegador; hierarquia corrente/navegação/metadados; eventos com letras maiores e linhas flexíveis; faixa explicativa ocupa a largura do componente.
- `src/Clients/SchoolGether.Web/Marketing/brand-palette.css`: superfícies escuras neutras com acento roxo; eventos verdes/lilás escuros e texto claro; rodapé menos saturado e FAQ sem fundo redundante.
- `Marketing/index.html`, `empresa.html`, `contactos.html`: versões dos dois CSS nos URLs para evitar reutilização da folha anterior.
- `DESIGN.md`: escala e cores públicas documentadas.
- `colaboracao-ia/ESTADO.md`: continuidade atualizada.

As duas folhas são apenas do site público. Não foram alterados painéis, autenticação, API, permissões, dados, preços, textos comerciais ou logótipos.

## Verificações

- `dotnet build src/Clients/SchoolGether.Web/SchoolGether.Web.csproj --configuration Release --no-restore`: aprovado, zero avisos/erros.
- Chromium: 390, 768, 1200, 1440, 1920 e 3840px, nos dois temas; empresa/contactos a 390 e 1440px no escuro. Total 16 vistas; sem deslocação horizontal, cortes de eventos ou erros JavaScript.
- Contraste medido nos textos correntes, eventos, navegação, perguntas, contactos e módulos: pelo menos 4,5:1 em todas as vistas verificadas.
- Separadores Agenda/Materiais e FAQ verificados; capturas desktop/móvel/4K e páginas institucionais inspecionadas.
- Ensaio anterior/posterior: eventos de 12px passam a aproximadamente 16px a 1920px; texto corrente 16,8px passa a 19,2px; morada 14,4px passa a 17,1px.
- Evidência local: `C:/PAP/artifacts/public-type-dark-20261202/` (não adicionar ao repositório).
- Impeccable: launcher falhou por falta de acesso à cache; lidas as instruções de tipografia, craft e contexto existente. Não foi executado o detetor automático.
- Revisão independente dos dois CSS e das capturas: sem achados bloqueadores. Limite: não ensaiados Firefox/Safari nem zoom de 200%; melhorias `:has()`/`text-wrap` degradam sem ocultar conteúdo.

## Integração e publicação

- Código enviado: `a01decd0c3a5eb6281e12764b4d69ea23296985a` no ramo indicado, associado ao PR #25.
- CI completo aprovado: https://github.com/Schoolgether-PAP/SchoolGether/actions/runs/46986659585.
- Artefactos publicados: `61d8636b84a643f2950dc5309f1189e95003f5c9`, preservando a história de gh-pages, sem force push. O pacote mantém os recursos anteriores e acrescenta os nomes de recursos gerados nesta compilação.
- Pages aprovado: https://github.com/Schoolgether-PAP/SchoolGether/actions/runs/46987173472.
- Test-PublicDeployment confirmou manifesto a01decd, bordas, recursos de adesão e health/ready 200.
- Chromium no endereço público confirmou as duas versões CSS de 02/12, eventos escuros, letras maiores, rodapé neutro, ausência de overflow e abertura do login. Capturas desktop/móvel e dados em `live-qa.json` na pasta local de evidência.
- API e TiDB não publicados nem alterados; não foi iniciada sessão ou escrita qualquer conta para este ensaio.
- Não foi feito merge do PR. Publicação dos artefactos e integração dos fontes são estados distintos.

## Próximo passo

A equipa revê e integra o PR #25. Em alterações posteriores, partir deste estado e confirmar novamente a publicação; os fontes mais recentes podem ser posteriores ao sourceCommit do pacote apenas por atualizações documentais.
