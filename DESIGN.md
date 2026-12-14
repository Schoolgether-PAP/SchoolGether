## Editor de tarefas — referência de 13/12/2026

A imagem Professor — Nova tarefa@1x define o editor: cabeçalho com voltar/guardar/publicar, coluna ampla de detalhes/anexo/escala, coluna lateral de prazo/publicação/pré-visualização. Mantém tokens claros/escuros, Public Sans e controlos nativos. Duas colunas no desktop; uma coluna abaixo de 900px (painéis laterais reorganizados); controlos de 44px e sem texto simulado. Contadores reais de 200/8000 caracteres e zona horária do navegador.

Guardar rascunho conserva o editor aberto e permite configurar anexo e escala existentes após ID confirmado. Sem autosave, agendamento, notificações, rich text ou rubricas por critérios. Ficheiros conservam limite 10 MB e quota institucional 100 MB. Publicação exige detalhes/escala/anexos confirmados. Divergência noutro separador mantém a versão anterior e exige carregar os dados atuais com confirmação de descarte. Uma publicação com resposta perdida confirma primeiro via GET, sem repetir quando já publicada.

43 testes focados aprovados, Release local atualizado em 63472 e revisão independente corrigida/confirmada. Sem inspeção visual automatizada devido ao bloqueio CUA já registado; sem publicação online.

## Filtros de tarefas — 13/12/2026

Listagem mantém linhas compactas e clique integral. Formulário superior: ano, título, estado e Aplicar filtros. Estados por papel derivados da API; Por entregar inclui vencidas, Em atraso é subconjunto. Não copiar contagens ou separadores ilustrativos sem dados. Filtros combinam com turma/disciplina e paginação recomeça se critérios mudam. Uma coluna até 600px com controlos de 44px. Revisão visual pendente pelo bloqueio CUA.

## Pesquisa única no Chat — 13/12/2026

A pedido do utilizador, retirar os botões Nova conversa e o formulário separado de destinatários. A barra «Pesquisar conversas e pessoas» pesquisa ambas as listas ao submeter; os resultados Pessoas permitem abrir a conversa privada pelas permissões existentes. Pesquisa vazia volta à lista de conversas. Manter recuperação de abertura incerta e proteção dos rascunhos.

## Conversas — referência aprovada em 13/12/2026

A imagem «Conversa — Lista e mensagens@1x.png» define a área de Chat: lista branca à esquerda, avatares por iniciais, seleção lilás, cabeçalho do destinatário, histórico sobre fundo suave e editor inferior. Mensagens recebidas têm superfície neutra; mensagens próprias usam o roxo da marca. Datas separam o histórico e cada mensagem conserva autor/hora reais. No telemóvel apresenta-se uma área de cada vez com Voltar. Os tokens existentes preservam claro/escuro. Pesquisa e nova conversa mantêm a API e as regras existentes.

A referência não constitui implementação de grupos, favoritos, não lidas, presença, escrita, confirmação de leitura ou anexos de chat: os contratos atuais não fornecem esses dados. Não mostrar controlos ou indicadores simulados. Os testes de conversas/conta passaram; comparação visual em navegador permanece pendente pelo bloqueio CUA previamente registado.

# SchoolGether — identidade e painéis

## Login e tarefas das turmas — 13/12/2026

Login conserva a composição/paleta: o título grande fica limitado à apresentação, sem eyebrow; contas guardadas usam título secundário normal e linhas nome/endereço/papel/ação, sem repetir e-mail quando é também o nome. Ações com pelo menos 44px, endereços quebráveis e coluna única até 560px. Trocar/Entrar novamente ficam desativados em envio.

No detalhe da turma, Tarefas navega para o espaço existente com turma/ano explícitos e lista filtrada no servidor. Voltar à turma recupera o detalhe com nova consulta autorizada; Tarefas no menu regressa à listagem geral após a guarda de rascunho. Publicações indisponível retirado. Sem duplicar editor dentro do detalhe nem apresentar dados ilustrativos.

Testes de renderização/navegação e revisão de código aprovados; verificação visual dos ajustes continua pendente pelo bloqueio do navegador. Não considerar leitura de CSS como prova de aparência em temas/móvel.

## Atividade — 13/12/2026

Atividade já dispõe de API/resumo funcional para professor e aluno, substituindo a indisponibilidade histórica desta área. Conserva o modo Operate e os tokens dos painéis profissionais: cabeçalho com data/Atualizar, ano letivo, duas secções académicas e agenda lateral que passa a coluna em ecrãs estreitos. Linhas WorkspaceRow com disciplina, título, contexto e estado; resultados conservam a escala real. Sem números ilustrativos, estado não lido ou barra de pesquisa simulada. Ligação «Ir para Tarefas» abre a lista geral do ano.

Falhas parciais e dados anteriores são explícitos; ausência de resposta não é vazio. Chaves/callbacks vinculam cada renderização ao ciclo de conta/ano. Revisão/testes de renderização aprovados; inspeção visual desta área pendente pelo bloqueio CUA ao URL local, incluindo comparação de temas/móvel. Não considerar a inspeção dos painéis anteriores como evidência visual desta página.

## Linhas de conteúdo — 11/12/2026

A referência de tarefas enviada pelo utilizador determina listas compactas com marca da disciplina, título, contexto/prazo e estado. A linha inteira abre a tarefa; não apresentar um botão «Abrir» separado. O professor encontra editar/publicar/arquivar num menu de três pontos, independente da abertura. Não inventar contagens, pesquisa ou estados que a API não fornece.

`WorkspaceRow` aplica um botão nativo com área de clique estendida e ações irmãs, sem botões aninhados. Foco visível, Enter/Espaço e estado desativado são obrigatórios. Materiais e planificações revelam os detalhes ao clicar na linha, com `aria-expanded` e `aria-controls`; os anexos mantêm controlos próprios e uma operação pendente impede recolher o material. As turmas usam todo o cartão existente e dispensam o botão de abertura duplicado. Preservar os temas claro, escuro e automático.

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


## Painéis profissionais — 10/12/2026
Referência fornecida: quatro PNG do ZIP «SchoolGether — Tarefas (design profissional)». Esta referência substitui o topo integrado de 04/12: cabeçalho roxo #503465, navegação lilás #F0EBF5, fundo #F8F6FB, superfícies brancas, divisórias #E4DDEC e ações roxas. A tipografia Public Sans e o logótipo real mantêm-se. `professional-panels.css` carrega depois das folhas existentes e aplica os tokens apenas aos quatro espaços de trabalho, sem alterar o site público nem o login.

Modo Operate: listas compactas, rótulos legíveis e ações por permissão. Tarefas usam identificador textual da disciplina, estado publicado/rascunho, data real e ações existentes. O detalhe separa enunciado/escala da resposta ou entregas/avaliação. Abaixo de 1200px as colunas do detalhe passam a uma; abaixo de 600px o título da tarefa ocupa a linha ao lado da identificação, sem competir com o estado.

Conservar os nomes no menu, sem botão de recolha nem sino. Perfil e definições continuam no cabeçalho; a pesquisa global ilustrada não é simulada. Contagens de entregas, separadores por estados do aluno, rubricas e devolução em lote não são inventados a partir das imagens: exigem contratos e regras próprios. Chat, tarefas e anexos locais já existem; a antiga nota de indisponibilidade destes módulos é histórica. Atividade continua indisponível. Tema escuro conserva as mesmas hierarquias com superfícies #292431 e #201C27 e texto claro.


## Pesquisa uniforme — 13/12/2026
Referências Tarefas — início e pesquisa / sem resultados aprovadas: barra única com sugestões e destaque, filtros em menus e etiquetas removíveis. Componente partilhado nas listagens com consultas reais, teclado e vazio com ações pertinentes ao papel. Tarefas têm contagens reais e busca por título/contexto antes da paginação; todos os anos inclui apenas contextos autorizados. Chat usa a mesma barra para conversas/pessoas e carrega conversas por scroll. Paleta, tema escuro, tipografia e navegação aprovados mantidos. Ver docs/unified-search.md. Visual ainda pendente por bloqueio CUA. A nota histórica de Atividade indisponível acima foi substituída pela entrega de13/12 em docs/activity-overview.md.
