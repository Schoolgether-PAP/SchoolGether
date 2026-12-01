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

## Verificação

Comparar os quatro perfis em claro/escuro e a 390px. Verificar os menus abertos/recolhidos, formulários, navegação e erro/vazio. Capturas com respostas HTTP controladas são evidência visual, não evidência de funcionamento da API online.
