# SchoolGether — identidade e painéis

Referência aprovada pelo utilizador em 01/12/2026: modelo 5 da segunda série. A identidade da empresa SaguiLearn mantém-se distinta da identidade do produto SchoolGether.

## Identidade

| Cor | Valor | Utilização |
| --- | --- | --- |
| Roxo escuro | #503465 | Cabeçalho e ações principais no tema claro |
| Roxo médio | #9475B5 | Seleção, foco e pormenores de navegação |
| Lilás claro | #D9C7EB | Capas de turmas e ações com texto escuro no tema escuro |
| Verde suave | #AACE91 | Capas alternativas e estados positivos com texto escuro |
| Verde escuro | #63903B | Indicadores e acentos secundários |

Logótipo original fornecido pelo utilizador: `schoolgether-brand.png`, conservado como fonte. A pedido do utilizador, `schoolgether-badge.png` é a versão para interface com exterior transparente e interior branco, preparada com a ferramenta de imagem. Não redesenhar o símbolo por CSS. O símbolo da SaguiLearn permanece no site institucional. Os painéis usam o logótipo SchoolGether e o nome legível no cabeçalho.

## Modo de utilização

Os painéis são interfaces de trabalho: navegação previsível, conteúdo legível, ações correspondentes às permissões e tratamento explícito de carregamento, vazio e falha. A tipografia mantém Public Sans, já alojada no projeto; não requer fontes externas.

- Cabeçalho compacto com identidade, área atual, preferências e controlos já implementados.
- Navegação lateral ligeiramente mais escura que a superfície, divisórias finas e área ativa indicada por cor e `aria-current`.
- Conteúdo alinhado ao topo e à esquerda, sem limite global de largura ou centragem vertical.
- Site público com margens laterais fluidas e sem teto de 1360px: introdução alinhada à esquerda e grelhas amplas. Conservar medidas de leitura nos parágrafos.
- Login em duas áreas amplas: apresentação do produto e formulário, com superfícies distintas, sem cartão flutuante. Uma coluna abaixo de 900px; campos de pelo menos 54px.
- Turmas em cartões com capa de cor; o cartão representa dados autorizados do curso, turma, disciplinas e ano letivo.
- Detalhe da turma com disciplinas reais e ações para os percursos pedagógicos existentes.
- Grelhas de indicadores com colunas/span coerentes; em telemóvel, uma coluna e navegação móvel existente.
- Manter tema claro, escuro e automático, com estado guardado apenas pelas preferências de apresentação existentes.
- Seletor de tema por ícone (sol/lua/monitor), com controlo nativo acessível sobreposto e alvo de 44px. Visível no cabeçalho móvel, fora do menu recolhido.
- No tema escuro, superfícies roxas alternadas separam secções; eventos e mensagens com fundo verde/lilás claro usam texto escuro. Os tokens no `#app` também abrangem login e rodapé.

## Perfis

Administrador global: contexto e áreas filtrados por permissões; instituições, administradores, auditoria, suporte e perfil conforme autorização. Administrador institucional: resumo, cursos/disciplinas/turmas, utilizadores, calendário, suporte, configuração e perfil. Professor: turmas, planificações, materiais, calendário, suporte e perfil. Aluno: turmas, materiais publicados, calendário e perfil.

As entradas Chat, Atividade e Tarefas nos membros têm estado explícito de indisponibilidade enquanto não existir backend. Não copiar dados ilustrativos ou localStorage dos protótipos para aparentar funcionamento. O suporte existente não substitui chat escolar ou manutenção de equipamentos.

## Limites de alteração

O site público conserva os seus conteúdos, estrutura, preços e ligações. A folha final `Marketing/brand-palette.css` aplica apenas a nova identidade; a folha `wwwroot/css/teams-workspace.css` trata a aplicação. Não alterar regras de negócio, isolamento institucional ou protocolo de recuperação de pedidos para satisfazer um layout.

As ações de materiais/planificações a partir de uma disciplina abrem a listagem geral do ano; a disciplina é apenas uma preferência validada para a criação. Não rotular essa listagem como filtrada exclusivamente pela turma.

## Legibilidade do site público — 02/12/2026

O site público usa uma base fluida entre o tamanho de texto do navegador e 1,25 vezes esse tamanho em ecrãs grandes; o Blazor mantém a sua escala própria. Texto corrente 1,125rem, navegação/rodapé 1rem e metadados 0,875rem. No calendário ilustrativo, títulos de eventos 0,9375rem e detalhes 0,875rem, com linhas adaptáveis ao conteúdo. Não voltar aos textos de 12px do protótipo quando a pré-visualização ocupa meia página.

No modo escuro público, usar superfícies neutras com ligeiro tom roxo: fundo #19171D, superfície #25222B e rodapé #211C28. Eventos verdes #2D3D32 com texto #E3EFDB; eventos lilás #40324D com texto #F0E5FB. Reservar verde claro e lilás claro para ações/acentos pequenos, sem preencher todo o calendário com cores do tema claro. Separadores discretos e perguntas frequentes sem blocos de fundo adicionais.

## Verificação visual

Comparar os quatro perfis em claro/escuro e a 390px. Verificar os menus abertos/recolhidos, formulários, navegação e erro/vazio. Capturas com respostas HTTP controladas são evidência visual, não evidência de funcionamento da API online.

### Consistência pública — 02/12/2026
- Navegação principal uniforme (1rem); títulos de secção partilham a mesma variável, incluindo Serviços adicionais e produto no telemóvel. Títulos dos cartões usam 1,15rem e ligações das funcionalidades 1rem.
- O modo escuro acompanha os grupos do claro: secções brancas passam a base #19171d; secções lilás a #292331; abertura a #352940. Fundos pertencem à secção inteira; workflow e FAQ internos transparentes.

## Página inicial aprovada — 04/12/2026
A versão 2, Presença, substitui a página inicial anterior. Marketing/index.html apresenta abertura fotográfica, recursos em #FFFCF7 no claro, carrossel automático sem controlos por pedido explícito, planos e FAQ. Remove-se a barra de comparação da versão pública. A folha e o script partilhados permanecem em Marketing/modelos; não editar o exemplar do modelo para tentar alterar automaticamente a página principal: são duas entradas HTML distintas. Preservar tema escuro, ligações dedicadas à empresa/contactos, rotas de adesão e compatibilidade das âncoras antigas. Privacidade pública está em Marketing/privacidade.html. As restrições anteriores de conservar o antigo layout público são substituídas por esta aprovação.

## Páginas públicas após revisão — 04/12/2026
A demonstração aprovada usa public-pages.css sobre o sistema da versão 2 em Home, Sobre nós, Contacto e Privacidade. Cabeçalho sem pesquisa e sem Serviços; Entrar é botão com texto em todos os tamanhos. CTAs de ação usam fundos contrastantes, planos têm superfície uniforme e o título de escolas no escuro é claro. O formulário de contacto prepara e-mail e informa que o envio é confirmado no programa de correio. Mantém-se a natureza conceptual das marcas na privacidade.

## Topo integrado dos espaços de trabalho — 04/12/2026
A proposta docente aprovada passa aos quatro perfis. workspace-chrome.css aplica o topo na cor do conteúdo, sem faixa roxa, com nome/papel no perfil à direita e três pontos para as definições de aspeto. Não apresentar botão para recolher o rail; conservar rótulos, contexto e favoritos mesmo com uma preferência antiga recolhida. Os menus móveis mantêm nomes e os conteúdos adaptam-se à função. WorkspaceAccountMenu usa as ações reais do espaço de trabalho; não copiar o comportamento simulado do protótipo.
