# Chat, tarefas e várias contas — proposta de funcionamento

Estado: funcionamento aprovado pelo utilizador em 06/12/2026 ("pode prosseguir com o as implementações do site"); implementação em curso, sem publicação.

## Pedido confirmado

O utilizador escolheu implementar Chat e Tarefas funcionais, com dados guardados, e manter várias contas com sessão aberta para trocar sem repetir a palavra-passe. Pediu pesquisa de conversas e uma barra de disciplinas para filtrar tarefas. Os seletores de ano em Turmas, Materiais e Planificações já estão implementados separadamente no ramo feature/workspace-filters-accounts.

Manter .NET 10, API única, MySQL/EF Core, contratos e clientes HTTP partilhados e Blazor WebAssembly. Preservar o desenho aprovado: cabeçalho discreto, perfil no topo, definições nos três pontos, navegação lateral com nomes. Não alterar preços, regras académicas ou permissões administrativas.

## Chat

Proposta do implementador: começar com conversas privadas entre duas pessoas, mensagens de texto e histórico persistido. Professores podem conversar com professores da mesma instituição e com alunos com quem tenham uma turma/disciplina atribuída em comum. Alunos podem iniciar ou responder a conversas com esses professores. Não há conversas entre instituições nem acesso de administradores às mensagens privadas por terem papel administrativo. Conversas de grupo, anexos, chamadas e indicadores de escrita ficam fora desta entrega.

Lista de conversas à esquerda e conversa selecionada à direita; em telemóvel, alternar entre lista e conversa com um botão Voltar. A pesquisa procura pelo nome do interlocutor e pelo texto das mensagens das conversas a que a conta tem acesso. Limpar a pesquisa repõe a lista. Mostrar estados de carregamento, erro, nenhuma conversa e nenhum resultado, sem exemplos inventados.

O botão Nova conversa apresenta apenas destinatários atualmente autorizados. Reutilizar a conversa existente do par em vez de criar duplicados. Mostrar autor e data/hora, ordenar mensagens cronologicamente e paginar o histórico. Atualizar a conversa visível por consulta periódica a cada cinco segundos enquanto o separador estiver visível; não prometer comunicação instantânea. Envio idempotente por client_id: repetir um pedido incerto não duplica mensagens e o texto só desaparece após confirmação. Não renderizar HTML enviado pelo utilizador.

Revalidar participantes, instituição e vínculo académico em cada leitura/envio, incluindo resultados da pesquisa. Proposta para perda de vínculo: deixar de disponibilizar a conversa ao utilizador afetado; conservar o histórico no servidor sem o expor no cliente. Contas desativadas não podem enviar/ler. Pesquisa paginada no servidor, sem carregar o histórico de toda a escola no navegador.

## Tarefas

Proposta do implementador: o professor cria uma tarefa para uma turma, disciplina e ano entre os seus contextos autorizados. Campos: título, instruções em texto e prazo com data/hora; guardar rascunho, editar, publicar e arquivar. O aluno vê apenas tarefas publicadas dos seus contextos autorizados e pode guardar/enviar uma resposta em texto. O professor consulta as entregas dos seus alunos e escreve feedback em texto. Não incluir classificações numéricas, ficheiros, rubricas ou pontos nesta entrega.

No topo, seletor de ano e barra de opções de disciplinas, incluindo Todas. Disciplinas obtidas dos contextos autorizados, identificadas por ID, sem confundir nomes iguais de cursos diferentes. Alterar a disciplina filtra os resultados e repõe a primeira página; conservar a seleção ao abrir e voltar de uma tarefa. Indicar nome da disciplina, turma, prazo e estado nos cartões. Em ecrãs pequenos a barra pode ter deslocamento horizontal sem alargar a página.

Proposta para prazos: guardar UTC e apresentar no fuso do navegador; formulário identifica o fuso usado. Entregas após o prazo continuam possíveis e ficam assinaladas como atrasadas. Antes de enviar, o aluno pode editar o rascunho; depois de enviada, a resposta fica fixa nesta entrega. Uma entrega por aluno e tarefa, com proteção contra repetições e edições concorrentes. Feedback só é visível ao aluno dessa entrega e ao professor autorizado. Não expor respostas de outros alunos. Arquivar retira a tarefa das listas normais, preservando entregas; pedir confirmação e impedir alterações a tarefas arquivadas.

## Troca de contas

No menu do perfil, listar as contas adicionadas com nome, e-mail, papel e indicação da conta ativa. Ações: trocar, adicionar outra conta, terminar a sessão de uma conta e terminar todas as sessões neste navegador. Entrar numa segunda conta não termina a primeira. Falhar ao adicionar uma conta conserva a conta ativa anterior.

Proposta do implementador: guardar refresh tokens por conta e origem da API em IndexedDB neste perfil do navegador; access tokens apenas em memória; nunca guardar palavras-passe. Os nomes/e-mails da lista são metadados locais e não prova de autenticação. Validar o perfil no servidor ao ativar uma conta e respeitar expiração/revogação. Contas expiradas mostram Entrar novamente; não trocar para um perfil apenas porque está na lista. Não incluir tokens nos URLs, logs ou registos de colaboração.

Sessões mantêm-se após recarregar ou voltar a abrir o navegador até expiração ou saída. Coordenar rotação de refresh tokens entre separadores através de bloqueio por conta e notificar alterações entre separadores; em ambientes sem mecanismo seguro de coordenação, pedir nova autenticação em vez de reutilizar um token em corrida. Remover uma conta limpa os seus tokens e tenta revogar a sessão remota; se a rede falhar, comunicar que a sessão local terminou mas não foi possível confirmar a revogação.

Ao trocar, invalidar a geração dos pedidos anteriores, limpar dados da vista e montar o painel da conta escolhida. Uma resposta HTTP atrasada nunca pode aparecer na conta seguinte. Não trocar durante gravações em curso; rascunhos com alterações exigem decisão explícita de continuar a editar ou descartar. Pedidos de criação com resultado incerto continuam a bloquear a troca até serem resolvidos pelo mecanismo existente. Não transportar rascunhos ou escolhas de turma entre contas.

## Arquitetura e verificação

Criar módulos de conversas e tarefas nas camadas Domain, Application, Infrastructure e API, com contracts e ApiClient partilhados; não reutilizar tabelas de suporte ou AcademicAssignment (atribuições docentes) como tarefas. Acesso aos contextos académicos por interfaces existentes ou extensão explícita das mesmas, não por consultas entre módulos. Escritas delimitadas por escopos e auditoria segundo os padrões atuais. Tabelas com institution_id, filtros de isolamento, chaves estrangeiras e índices adequados; migrações EF Core sem alteração manual à base. Confirmar autorização no servidor em todos os endpoints, não só na interface.

Construir primeiro o percurso Web pedido. Contratos e API utilizáveis pelo cliente móvel; ecrãs MAUI seguem a regra da raiz para novas funcionalidades, com adaptação ao cliente existente e verificação apenas das plataformas afetadas. Não confundir compilação com execução num dispositivo.

Verificação exigida: regras de destinatários e contextos; isolamento entre instituições e entre alunos; conta expirada/desativada; pesquisa e paginação; idempotência e conflitos; prazo e fuso; refresh concorrente e resposta tardia após troca; logout individual/global local; seleção por disciplina e estados vazios; fluxos no navegador em desktop e móvel com contas fictícias e API/base de testes. Rever migrações num ambiente temporário, nunca em produção para testar.

Entrega em incrementos independentes: contas, Chat e Tarefas, cada qual com testes e registo. Preparar demonstração local com API real de testes. Commit/push e revisão conforme protocolo do repositório; publicação e migrações de produção são uma etapa posterior, identificada separadamente.

## Decisões para aprovação

As escolhas marcadas como proposta — destinatários privados, pesquisa no conteúdo, tarefas com entrega/feedback em texto e sessões persistentes neste navegador — são sugestões do implementador, não requisitos já confirmados pelo utilizador. A aprovação deste documento fixa esse comportamento; as escolhas técnicas restantes cabem ao implementador dentro das regras do repositório.
