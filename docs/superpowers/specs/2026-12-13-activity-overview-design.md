# Atividade — resumo académico

Pedido: continuar o desenvolvimento; prioridade escolhida pelo utilizador: Atividade, com resumo de tarefas, prazos, avaliações e eventos. Conservar o design roxo aprovado e linhas inteiramente clicáveis.

## Funcionamento

- Professor e aluno dispõem de Atividade no menu existente. Mantém-se Turmas como entrada inicial para não mudar a navegação aprovada.
- Seletor de ano letivo para tarefas; Atualizar permite obter um resumo novo. Datas de calendário em Europe/Lisbon. Calendário cobre hoje e os seis dias seguintes (intervalo exclusivo no início do oitavo dia), incluindo eventos já em curso.
- Aluno: tarefas publicadas por entregar, incluindo rascunhos próprios e atrasos; avaliações/comentários de entregas próprias disponíveis. Uma nota zero é uma avaliação. Ordenar pendentes pelo prazo; resultados pela atualização mais recente.
- Professor: tarefas publicadas com prazo futuro e entregas por avaliar. Uma entrega com escala numérica/menções precisa de nota; sem escala, precisa de comentário não vazio. Não incluir alunos atualmente sem matrícula ativa no contexto, contas bloqueadas/inativas nem tarefas de outros docentes.
- Mostrar contagens totais e até seis linhas por grupo, com texto explícito de resumo limitado e ligação «Ir para Tarefas», que abre a listagem geral do ano (não uma lista filtrada pelo estado). Não designar resultados como novos/não lidos: não há recibos de leitura.
- Cada tarefa abre o detalhe atual autorizado, mesmo fora da primeira página; um evento abre o detalhe no calendário. Os detalhes são novamente consultados, sem transportar texto privado no estado de navegação.
- Falhas de tarefas e calendário independentes: uma não apaga a outra nem equivale a uma lista vazia. Atualização conserva apenas resultados confirmados do mesmo ano/conta e identifica dados anteriores. Troca de ano limpa o resumo de tarefas anterior; troca de conta cancela e limpa todos os resultados. Ações antigas não navegam após troca de conta.

## Arquitetura e limites

Adicionar uma projeção de leitura no módulo Coursework, reutilizando autenticação, contextos académicos e diretório de alunos. A UI compõe esta projeção com o calendário existente; não lê tabelas nem faz pedidos por tarefa. Sem tabelas/migrações, dependências novas, alterações MAUI, notificações push, cobrança ou publicação online.

Contrato GET `api/v1/coursework/activity?academicYear=2026%2F2027`: `CourseworkActivityResponse(AcademicYear, GeneratedAtUtc, PendingCount, OverdueCount, ReviewCount, ResultCount, Pending, Reviews, Results)`. Listas até seis `CourseworkActivityItemResponse(TaskId, Title, ClassName, UnitName, DueAtUtc, IsDraft, PendingReviews, AssessmentNumber, AssessmentLabel, Feedback, Scale)`, reutilizando `CourseworkScaleResponse` para preservar tipo, mínimo, máximo e precisão. Professor: Pending=futuros publicados, ReviewCount=entregas por avaliar, Reviews=uma linha por tarefa com PendingReviews; Results vazio. Aluno: Pending=por entregar, Results=entregas com nota/comentário. Contagens e limitação antes da paginação em SQL; só metadados mínimos. Não devolver resposta do aluno, anexos ou nomes de colegas.

Decisões do implementador: seis linhas por grupo, sete dias de calendário, entrada inicial preservada; podem ser ajustadas sem migração. Contagens são um retrato de leitura e podem mudar entre consultas concorrentes; detalhe continua autoridade.
