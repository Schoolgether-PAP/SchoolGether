# Versão 2 como página inicial — Codex — 04/12/2026

## Pedido e implementação
O utilizador aprovou a versão 2 com os ajustes de fotografia, botões, carrossel e fundo dos recursos e pediu subi-la para GitHub. Promovida a opção escolhida ao endereço principal, mantendo os exemplares de comparação.

- Marketing/index.html: versão Presença, metadados institucionais, sem barra comparativa; caminhos de marca/imagem/ícones/CSS/JS/empresa/contactos/adesão adaptados à raiz.
- Marketing/privacidade.html: página dedicada à entrada pública, sem retorno obrigatório à galeria.
- Marketing/modelos/models.js: resolve ícones dinâmicos e resultados de pesquisa pela localização do script; funciona na raiz e nos modelos.
- Marketing/modelos/models.css: elimina espaço reservado à comparação na homepage. Versão do script atualizada nos cinco modelos.
- Marketing/public-routing.js: mantém as entradas antigas ?view=entrar/aderir/area e traduz âncoras antigas para Home/Serviços.
- scripts/Test-PublicDeployment.ps1: verifica a página realmente publicada, três planos, carrossel sem controlos e fundo #FFFCF7, mantendo verificações da adesão/API.
- DESIGN.md, README de modelos e ESTADO.md: decisão aprovada e continuidade.

## Validação
- Web Release aprovado, zero avisos/erros.
- Chromium em 390/1440/3840px e ambos os temas: seis vistas, sem erros JavaScript/recursos falhados/overflow; imagens, planos, fundo e carrossel aprovados.
- Pesquisa de contacto abre a página correta a partir da raiz e dos modelos; ícones de tema corretos; FAQ e privacidade verificadas.
- Âncoras antigas inicio/produto/funcionalidades traduzidas. Entrada ?view=entrar redireciona à app mantendo parâmetros e apresenta o login.
- Evidência local: C:/PAP/artifacts/publish-homepage-v2-20261204/.

## Publicação
Revisão, CI e publicação em preparação. Publicar apenas os ficheiros institucionais, conservar recursos app/ existentes, anotar appSourceCommit separado do sourceCommit público. Não alterar API/base de dados nem efetuar merge automaticamente. PR #26 reúne a alteração.

## Revisão independente
Revisão sem outras regressões de caminhos, ligações ou scripts. Identificada e corrigida a contagem de planos no verificador: aceita espaços finais nas classes. Confirmadas três correspondências e sintaxe PowerShell válida.


## Resultado final
- Código enviado: 404c22be6b90265c5f949ed3f38123c7f0dd4183, ramo feature/homepage-three-models.
- CI aprovado: https://github.com/Schoolgether-PAP/SchoolGether/actions/runs/47315466181.
- Publicação estática: gh-pages bd8601c364a97529eb6b9ca74539febc78777084; Pages aprovado: https://github.com/Schoolgether-PAP/SchoolGether/actions/runs/47315915127.
- Verificação pública em 04/12 às 10:27 UTC: homepage Model2, três planos, #FFFCF7, sem aviso antigo; recursos da adesão preservados; health/ready 200.
- Chromium no endereço público: seis vistas (390/1440/3840, claro/escuro), sem erros; pesquisa, ícones, FAQ, privacidade, âncoras e redirecionamento de login aprovados.
- App conservada em cbae5881ec5fabda1d2490642ba99dfb36a1ce15, identificada por appSourceCommit. API e base de dados sem alterações.
- PR #26 atualizado e pronto para revisão, sem merge. Página inicial pública: https://schoolgether-pap.github.io/SchoolGether/?v=20261204-v2.

