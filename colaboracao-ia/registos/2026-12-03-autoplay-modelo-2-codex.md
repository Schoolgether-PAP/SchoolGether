# Reprodução automática do modelo 2 — Codex — 03/12/2026

## Pedido e alteração
O utilizador pediu expressamente movimento automático sem botão de reprodução/pausa, substituindo a decisão anterior do carrossel no modelo escolhido.

- Modelo 2: removido o botão do HTML; faixa marcada com data-carousel-autoplay e classes iniciais de movimento. Retirado tabindex do contentor decorativo.
- models.js: a configuração automática inicia continuamente a faixa, inclusive quando o sistema comunica movimento reduzido, conforme o pedido explícito. Não se alteram preferências do sistema ou do navegador. Modelos 1/3 conservam os controlos e a preferência anterior.
- Atualizada versão JS nas cinco páginas de modelos. CSS, fotografia, botões e percursos comerciais mantidos.
- Não se deve apresentar este modelo como cumprindo o critério de acessibilidade de pausa de animações contínuas: a remoção dos controlos é um requisito explícito desta proposta.

## Verificação
Chromium: medição real do deslocamento automático aprovada em oito combinações (390/1440px, dois temas e duas preferências de movimento). Sem botão/scrollbar/overflow/erros JavaScript. Modelos 1/3 conservam controlos e pausa inicial em movimento reduzido. Web Release aprovado, zero avisos/erros. Revisão em curso.

## Entrega
Registar CI, código e publicação após validação. PR #26; apenas pasta modelos será publicada.
