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

