# Hierarquia e fundos públicos — Codex — 02/12/2026

## Pedido e causas
Uniformizar títulos/menu e reproduzir no escuro a distribuição de cores do claro. SchoolGether tinha 1,12rem contra 1rem dos restantes links; Serviços adicionais tinha 2rem contra 2,65rem dos restantes títulos. O seletor `.workflow` pintava apenas a grelha interna, produzindo a faixa da captura do utilizador.

## Alterações
- Marketing/refinements.css: escala comum dos títulos de secção, incluindo produto no móvel; navegação uniforme; títulos de cartões/FAQ a 1,15rem e ligações de funcionalidades legíveis a 1rem.
- Marketing/brand-palette.css: mesma distribuição do tema claro, com base escura, secções lilás escuras e abertura mais marcada. Workflow e FAQ internos transparentes, fundos na secção inteira.
- Marketing/index.html, empresa.html, contactos.html: versões CSS `20261202-sections`.
- DESIGN.md e ESTADO.md: decisões e continuidade atualizadas.

Os caminhos Marketing são relativos a src/Clients/SchoolGether.Web/. Sem alterações de API, dados, preços, autenticação ou painéis.

## Verificação
- Web Release: compilação aprovada, zero avisos/erros.
- Chromium: 16 vistas, 390–3840px, dois temas e páginas institucionais; sem overflow, cortes do calendário ou erros JavaScript. Contraste dos papéis medidos pelo menos 4,5:1.
- Comparação direta a 1920px: três links a 17,072px e seis títulos principais a 45,2408px nos dois temas. Workflow transparente e secções com os fundos esperados.
- Captura da secção funcionalidades escura inspecionada: sem faixa interna; ligações e títulos alinhados.
- Primeira passagem do verificador detetou cores intermédias durante uma transição de tema. O ensaio foi corrigido para desativar transições antes da medição e a passagem completa ficou aprovada; não era falha de contraste em estado estável.
- Evidência local: C:/PAP/artifacts/public-sections-20261202/. Não ensaiados Safari/Firefox.
- git diff --check aprovado.

## Entrega
Revisão, CI, commit/push e publicação por concluir. PR #25 mantém a integração dos fontes separada dos artefactos publicados.
