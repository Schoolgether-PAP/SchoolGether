# Três modelos para a página inicial — Codex — 03/12/2026

## Pedido e decisões
O utilizador forneceu um desenho em caderno e quatro referências de sites. Pediu três propostas completas com Home, Sobre nós, Serviços, Contacto, pesquisa, introdução promocional/fotografia/contacto/depoimentos, recursos, carrossel de escolas, planos, FAQ e rodapé. Autorizou criar nomes e logótipos de escolas. A paleta de cinco cores e a distinção empresa SaguiLearn/produto SchoolGether mantêm-se.

## Implementado
- Pasta `src/Clients/SchoolGether.Web/Marketing/modelos/`: galeria de comparação, três páginas completas, CSS/JS partilhados e privacidade.
- Ligação: institucional claro, fotografia lateral e recursos coloridos. Presença: fotografia panorâmica, recursos elevados e FAQ roxa. Horizonte: editorial lilás, recursos em linhas, carrossel roxo e planos em verde suave.
- Pesquisa local, estados vazio/sem resultados, menu móvel/Escape, tema claro/escuro, FAQ, área de depoimentos e carrossel com pausa/hover/foco/redução de movimento.
- Imagem gerada integrada e otimizada para WebP; ícones Lucide 1.86.0 locais com licença. Logos escolares conceptuais compostos com ícones e tipografia, sem reproduzir instituições existentes.
- Nomes/símbolos de escolas identificados como exemplos; sem inventar clientes ou depoimentos. Botão Depoimentos abre estado à espera de relatos autorizados.
- Planos e identificadores reais conservados. Sobre nós/contacto/login/adesão ligam aos percursos existentes.
- README local documenta recursos, origem da imagem e próximos passos. Sem alterações da página inicial ativa, painéis, API ou base de dados.

## Verificação
- Chromium: 24 vistas, modelos 1/2/3, dois temas, 390/768/1440/3840px. Sem overflow horizontal, imagens falhadas ou erros JS/HTTP; cinco secções em cada página e planos com os três identificadores corretos.
- Exercitados menu/Escape, pesquisa com acentos, sem resultados e entrada com marcação HTML, fecho dos resultados, depoimentos, pausa do carrossel, tema, FAQ e redução de movimento.
- Capturas desktop dos três e versão móvel Horizonte inspecionadas; imagens reais da galeria exportadas das páginas.
- Corrigida a cor secundária dos resultados na versão roxa do cabeçalho do modelo 3. Repetidas as 24 vistas após a correção: aprovadas. Web Release compilado com zero avisos/erros. Contraste dos textos de recursos, escolas, planos, FAQ e rodapé medido nos três modelos e dois temas: mínimo 4,5:1. Galeria com três opções e imagens verificada. Revisão independente encontrou estreitamento excessivo do texto do modelo 2 a 768px; corrigido max-width para ocupar a coluna e repetidas as 24 vistas/interações, aprovadas. Revisor confirmou 339px de texto e altura de 650px nessa vista, sem pendências. Clarificado que são pedidos de suporte, com formação/acompanhamento adicional à parte. Publicação em curso.
- Evidência local: C:/PAP/artifacts/homepage-models-20261203/. Imagem de origem e scripts de preparação ficam fora do Git.

## Próximo passo
Publicar os modelos numa rota de comparação, fornecer os três links e aguardar a escolha antes de substituir a página principal. Integração e publicação serão registadas separadamente.
