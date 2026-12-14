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
Revisão independente sem achados acionáveis. Código c950873bd79c81c532d3f25fec8f3d53c10b94c3 enviado no PR #26, sem merge; CI aprovado: https://github.com/Schoolgether-PAP/SchoolGether/actions/runs/47103672780. Apenas pasta modelos publicada no gh-pages 333c2e1ad9900c9bb4c76fc8b56bcfc277cda687; Pages aprovado: https://github.com/Schoolgether-PAP/SchoolGether/actions/runs/47104170859. Manifesto próprio confirmado e oito combinações repetidas no site online: movimento automático real aprovado, zero controlos e sem erros. URL: https://schoolgether-pap.github.io/SchoolGether/modelos/modelo-2.html?v=20261203-autoplay. Este registo final é documental e não altera as páginas publicadas.
