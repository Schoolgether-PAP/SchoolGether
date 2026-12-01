# Layout amplo, logótipo e novo login — 01/12/2026

## Pedido

Aproveitar a largura da página, remover o fundo exterior do logótipo e melhorar
a apresentação do login. Mantido o branco dentro do círculo do logótipo, de
acordo com a preferência anterior do utilizador.

## Implementação

- `Marketing/wide-layout.css` elimina o teto de 1360px, aplica margens fluidas,
  alinha a introdução à esquerda e amplia grelhas, planos e perguntas frequentes.
  A introdução usa duas colunas no desktop; adaptação para uma coluna no móvel.
- `schoolgether-badge.png`: variante RGBA criada com imagegen, exterior
  transparente e interior branco. O original foi preservado. Imagem aplicada
  no site público, fallback, login e cabeçalhos dos quatro perfis.
- `IdentityPage.razor`, recursos e `css/login-layout.css`: apresentação ampla à
  esquerda e formulário à direita. Uma coluna abaixo de 900px; superfícies,
  campos de 54px e ações coerentes com os temas claro/escuro.
- Mantidos eventos do formulário, limites/validação, estados ocupados, foco,
  autocomplete e semântica de erro. Sem mudanças da API, permissões ou dados.

## Verificação

- 17 testes Web aprovados; pacote Release gerado com --no-restore.
- Navegador em 1265px: login com colunas 683/582px, campos de 54px e sem
  deslocamento horizontal. Temas claro/escuro e validação de campos vazios
  confirmados. Nenhuma credencial real foi utilizada.
- Início em 680px: conteúdo e introdução com 644px, sem deslocamento horizontal.
  Imagem circular visível sem o antigo quadrado branco exterior.
- Composição desktop também inspecionada numa moldura de 1600px. Esta moldura
  é apenas artefacto local de verificação e não faz parte do código do produto.
- PNG inspecionado: RGBA 1254x1254, alpha exterior 0. Não se alterou a imagem
  com scripts; a ferramenta de imagem foi utilizada para o recorte.

Pré-visualização em http://127.0.0.1:57643/. Envio do ramo/PR não equivale a
publicação online. Plano de colaboração e DESIGN.md atualizados.
