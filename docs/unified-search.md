# Pesquisa nas listagens — 13/12/2026

A barra `WorkspaceSearch` substitui os blocos de pesquisa e filtros permanentes nas listagens existentes. Escrever dispara pesquisa após 250 ms; sugestões destacam correspondências literais sem interpretar HTML. Setas percorrem sugestões, Enter abre/aplica e Esc fecha. Os filtros pertinentes ao módulo usam `WorkspaceFilter`, etiquetas removíveis e Limpar tudo. Ações de criação respeitam o papel e os contextos autorizados.

## Âmbito por área

- **Tarefas:** título, disciplina ou turma, filtros de ano/turma/disciplina/estado/prazo, sugestões de tarefas e atalhos de turma/disciplina com contagens reais. Pesquisa e contagem são feitas na API antes da paginação. Resumo docente usa rascunhos, tarefas ativas, prazos desta semana e entregas efetivamente por avaliar. A semana segue Europe/Lisbon. Vazio oferece limpar filtros, procurar em todos os anos e criar com o título pesquisado quando permitido.
- **Materiais e planificações:** título ou contexto autorizado, publicação, turma, disciplina e ano; todos os anos consulta os contextos reais, incluindo anos antigos fora da lista visual corrente. Criar após pesquisa global usa o ano do contexto escolhido. Planificações são paginadas em SQL.
- **Académico:** cursos, turmas, disciplinas, inscrições, atribuições e seletores de aluno/professor/disciplina usam a barra comum e os filtros pertinentes às respetivas APIs. O detalhe das turmas pesquisa a lista de contextos autorizados do ano.
- **Calendário:** pesquisa no intervalo inteiramente carregado e identificado (mês/semana), com estado em menu; não promete pesquisa em anos não carregados.
- **Suporte e plataforma:** pesquisa e estados nas listagens suportadas; navegação do painel global limita sugestões às áreas autorizadas, auditoria mantém consulta real. Não se adicionam pesquisas fictícias em formulários/detalhes ou sobre uma página isolada de dados.
- **Chat:** uma barra procura conversas e pessoas, mostra sugestões navegáveis e destaca nomes. A lista de conversas acumula páginas ao deslocar, sem Anterior/Seguinte; em falha há Repetir. A paginação da pesquisa de destinatários e o carregamento de mensagens antigas são operações distintas e mantêm os controlos próprios.

## Integridade

Respostas antigas não substituem o pedido atual; filtros alterados durante carregamentos são retomados ao terminar. Alteração de conta cancela/invalida operações. A API preserva isolamento por instituição, atribuições e matrículas ativas e visibilidade de publicação. Facetas não são calculadas apenas sobre a página atual. O roster docente é obtido numa consulta coletiva autorizada, sem consultas por turma a cada tecla. Rascunhos do Chat e confirmação de abandono mantêm-se ao escolher uma sugestão.

## Verificação desta entrega

- Web: **167/167** testes aprovados, incluindo oito regressões de pesquisas durante carregamentos e duas de módulo JavaScript opcional indisponível.
- HTTP: cenário UnifiedSearch **1/1**, regressões de atividade/filtros/paginação **7/7**, sem ignorados nestas execuções. Cliente tipado: **1/1** verifica quatro clientes, codificação e compatibilidade de argumentos.
- JavaScript: **2/2** testes com observador simulado, incluindo painel móvel escondido; não são testes de navegador.
- Oracle MySQL 8 temporário: **1/1 UnifiedSearch + 1/1 Activity**, sem ignorados, evidências TRX em `C:/PAP/artifacts/unified-search-20261213/roster-batch`. Instâncias temporárias encerradas/removidas pelo helper.
- API e Web Release compiladas; demonstração usa fixture local com dados fictícios, separada da anterior. Smoke HTTP: seis tarefas, dois contextos, uma correspondência e vazio verdadeiro. Revisões independentes de backend, componentes/Chat e restantes áreas concluídas, correções confirmadas.
- Visual desktop/móvel/temas ainda não inspecionado nesta entrega: a ferramenta CUA bloqueou o acesso anteriormente, sem contorno por outros canais. A compilação e os testes não provam fidelidade visual ao PNG.

Demonstração atual: http://127.0.0.1:63476/app/?view=area (API local63474). A anterior63472 foi preservada, incluindo o estado em memória. Logs/helpers ficam fora do repositório, em `C:/PAP/artifacts/unified-search-20261213`. Sem commit, push, migração ou publicação online.

As funcionalidades adicionais ilustradas no editor — gravação automática, agendamento, editor rico e critérios/rubricas — continuam pendentes de implementação; esta entrega conclui a prioridade de pesquisa. O editor existente conserva gravação explícita, anexos privados, escala e publicação confirmada. Limite de ficheiros10MB preservado.
