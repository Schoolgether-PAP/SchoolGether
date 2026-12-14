# Avaliação configurável das tarefas — proposta para aprovação

## Objetivo e decisões do utilizador

Dar ao professor uma forma de avaliar as respostas entregues nas tarefas já existentes, com uma escala definida por si. O utilizador confirmou escalas numéricas e escalas por menções. Esta proposta completa os detalhes ainda não aprovados; não representa funcionalidades implementadas.

## Funcionamento proposto

Ao preparar uma tarefa, o professor escolhe uma das modalidades: apenas feedback, escala numérica ou escala por menções. Apenas feedback é a opção inicial. A configuração pertence à tarefa, não altera outras tarefas nem as configurações institucionais. Não haverá nesta primeira entrega um catálogo separado de escalas reutilizáveis.

Na escala numérica, o professor define o nome, mínimo, máximo e número de casas decimais permitido (0, 1 ou 2). Exemplos: Valores, 0 a 20, uma casa; Percentagem, 0 a 100, zero casas. São aceites limites entre -1 000 000 e 1 000 000, com até duas casas e mínimo inferior ao máximo. O nome tem 1–80 caracteres após retirar espaços exteriores. Os limites devem ser representáveis nas casas decimais escolhidas. A aplicação valida a precisão e os limites; nunca arredonda silenciosamente nem converte para outra escala.

Na escala por menções, o professor define um nome e entre 2 e 20 menções ordenadas, com 1–80 caracteres cada. Exemplos: Insuficiente, Suficiente, Bom, Muito Bom. Menções vazias ou repetidas após normalizar espaços exteriores e maiúsculas/minúsculas são rejeitadas. A ordenação é de apresentação, sem conversão automática em pontos ou cálculo de média.

A escala pode ser alterada enquanto a tarefa está em rascunho e fica fixa quando a tarefa é publicada. O aluno consegue consultar a escala no enunciado antes de entregar. Uma alteração numa tarefa nova não reinterpreta notas anteriores. A opção apenas feedback também fica fixa após publicação nesta primeira entrega.

O professor proprietário consulta as entregas concluídas e regista a nota ou a menção, com comentário facultativo. Pode também deixar só comentário, mesmo numa tarefa com escala. Não é possível avaliar uma resposta ainda em rascunho ou criar uma avaliação vazia. Zero é uma nota válida quando está dentro da escala; ausência de nota não é zero.

Ao guardar, a avaliação fica imediatamente visível apenas ao aluno respetivo, tal como o feedback atual. O professor pode corrigir a avaliação posteriormente; a gravação substitui nota e comentário em conjunto, com confirmação explícita para retirar uma nota existente. Uma correção pode remover só a nota e conservar comentário, ou só o comentário e conservar nota. Retirar a avaliação inteira requer uma ação explícita e confirmada, distinta de guardar campos vazios. O histórico de auditoria identifica autor, momento, operação e entidade; não copia o texto da resposta, o comentário nem a nota para os logs gerais.

A avaliação não modifica texto, anexo, data nem estado da entrega. Tarefas arquivadas mantêm os dados, seguindo as regras atuais de arquivo e consulta; esta entrega não cria uma nova página de arquivo.

## Preservação e permissões

- Tarefas existentes, incluindo publicadas, continuam em apenas feedback. Comentários, entregas, ficheiros e versões anteriores são preservados na migração.
- Professor só avalia tarefas de que é proprietário, num contexto académico ainda autorizado. Aluno vê só a própria avaliação. Outros professores, instituições e administradores não ganham acesso pedagógico por conhecerem identificadores.
- Verificar permissões na API, não apenas esconder controlos. Não permitir avaliar rascunhos nem tarefas arquivadas.
- Usar a versão atual da resposta para impedir que duas gravações sobrescrevam alterações de outro separador. Em conflito, conservar o que o professor escreveu e exigir revisão dos dados atuais.
- Se a ligação falhar depois do envio, consultar a avaliação guardada antes de anunciar sucesso ou repetir. Não tratar uma resposta incerta como falha confirmada; uma repetição não pode restaurar dados antigos por cima de uma correção posterior.
- Alterar conta ou página com uma avaliação por guardar exige a proteção de rascunhos já usada. Durante uma gravação pendente, bloquear mudanças que descartariam o pedido. Uma resposta antiga não pode reaparecer na conta seguinte.
- Guardar a escala e o resultado por tarefa/resposta na base de dados. Sem armazenamento exclusivo no navegador.

## Integração e escolhas técnicas propostas

Conservar .NET 10, API ASP.NET Core, EF Core/MySQL, Contracts e ApiClient partilhados e Blazor WebAssembly. A avaliação fica no módulo Coursework, junto das tarefas e entregas; não criar um segundo sistema de atividades. Sem bibliotecas novas. Novos campos opcionais ou entidades internas devem seguir as convenções de institution_id, row_version, auditoria e migrações EF do projeto.

A escolha entre colunas e configuração serializada, os nomes dos contratos e endpoints e os limites de tamanho dos pedidos ficam para o plano técnico. A representação tem de preservar exatamente os decimais e a ordem das menções. Contratos aditivos devem permitir aos clientes anteriores continuar a dar feedback sem apagar uma nota já guardada. A atualização de feedback existente conserva a nota; uma operação específica de avaliação atualiza ambos quando pedida pelo novo cliente.

Textos em português nos recursos; erros em ProblemDetails; teclado, labels e mensagens acessíveis. Conservar o desenho aprovado dos painéis, adaptado à tarefa. A primeira entrega contempla API, site e testes; ecrãs MAUI seguem numa etapa posterior, conforme a prioridade ao site já aprovada. Não mudar o formato da resposta/anexos.

## Fora desta entrega

Pautas ou classificações oficiais, médias, ponderações, critérios/rubricas, cálculo automático, gamificação, notificações novas, aprovação institucional de notas, divulgação diferida e catálogo de escalas. Não inferir a escala a partir do ano escolar nem apresentar uma escala escolhida pelo professor como exigência legal.

## Validação necessária

Testes de domínio para limites, casas decimais, menções e imutabilidade após publicação; API para isolamento, permissões, respostas entregues, correção/remoção e conflitos; cliente/UI para apresentação de nota zero, ausência de nota, rascunhos, perda de resposta e mudança de conta. Migração MySQL temporária deve preservar comentários, entregas e ficheiros anteriores. Demonstração com professor/aluno fictícios e verificação em computador e largura móvel. Sem base pessoal ou de produção nos testes.

## Estado e publicação

Proposta escrita e aprovada pelo utilizador em 08/12/2026, incluindo escala por tarefa, fixação após publicar e visibilidade imediata ao guardar. Revisão prévia sem questões materiais em aberto. Plano: ../plans/2026-12-08-coursework-assessment.md. Desenvolvimento e demonstração locais; nenhuma publicação no GitHub ou aplicação de migrações de produção sem instrução do utilizador.
