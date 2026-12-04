# Ajustes do modelo 2 — Codex — 03/12/2026

## Pedido
Utilizador escolheu a segunda proposta e pediu carrossel automático semelhante à referência, flutuante, sem a barra da captura; fotografia sem cortar a cabeça e botões mais arredondados. Ajustes na proposta Presença, ainda na rota modelos/modelo-2.html.

## Causas e implementação
- A faixa passava a overflow-x:auto quando o sistema indicava movimento reduzido e escondia o botão, impedindo iniciar o movimento. Agora não apresenta scrollbar e conserva Reproduzir/Pausar visível. O arranque respeita a preferência do sistema; o visitante pode permitir animação explicitamente. A pausa conserva a posição e a cópia repetida da faixa, evitando salto. Não se alteram preferências do sistema.
- Modelo 2: logótipos monocromáticos mais marcantes, faixa com divisórias finas e máscara de esbatimento lateral, deslocação contínua para a esquerda e flutuação vertical de 3px. Hover já não interrompe este modelo; pausa explícita e foco continuam disponíveis.
- Foto reposicionada no topo em todos os tamanhos; ajuste horizontal a 70% no móvel. Botões, pesquisa e controlos mais arredondados.
- models.css/models.js e versões nas cinco páginas de modelos. Os modelos 1/3 apenas recebem a correção comum do controlo em movimento reduzido e versão dos recursos.

## Verificação
- Web Release aprovado, zero avisos/erros.
- Dez vistas Chromium: 390/768/1440/1920/3840px, dois temas. Sem overflow horizontal, posição vertical da imagem no topo, botões com raio 999px e máscara aplicada.
- Medido movimento real entre frames, deslocação para a esquerda, pausa sem mudança de posição, preferência reduzida inicialmente respeitada e reprodução explícita disponível. Controlos comuns também verificados nos modelos 1/3.
- Capturas de abertura/faixa em ambos os temas e móvel; desktop claro inspecionado e cabeça completa confirmada.
- Evidência local: C:/PAP/artifacts/model2-carousel-20261203/.

## Entrega
Revisão independente encontrou a flutuação vertical ainda ativa durante foco e hover dos modelos 1/3 ignorado após reprodução explícita em movimento reduzido. Corrigidos ambos e repetidas as dez vistas e cenários de movimento/foco/hover, aprovados. Revisor confirmou ambas as correções em Chromium sem novas pendências. Código final 642d91db33ed4f753088448c6e0f298d536a3a53 enviado no PR #26, sem merge; CI aprovado: https://github.com/Schoolgether-PAP/SchoolGether/actions/runs/47100307422. Publicados apenas recursos dos modelos no gh-pages 4385ffa7ec44470f0fb0fd0255bc990701bfce30; Pages aprovado: https://github.com/Schoolgether-PAP/SchoolGether/actions/runs/47100851908. Manifesto modelos/deployment.json confirmado. Dez vistas e cenários de movimento/foco/hover repetidos no endereço público, aprovados, sem erros JavaScript. Link: https://schoolgether-pap.github.io/SchoolGether/modelos/modelo-2.html?v=20261203-carousel. Este seguimento documental não altera o pacote. Continuar no PR #26 e publicar apenas recursos dos modelos; página principal e aplicação não fazem parte deste ajuste.
