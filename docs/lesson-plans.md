# Planificações de aulas

## Funcionamento

O professor consulta e gere as próprias planificações nos contextos académicos autorizados. Cada planificação guarda título, data, objetivos, conteúdo e recursos, associados a curso, turma, disciplina e ano letivo. O contexto fica fixo depois da criação. A administração não recebe acesso pedagógico adicional.

As novas planificações são privadas por omissão. O professor pode publicar no formulário ou pelo menu de ações e retirar a publicação a qualquer momento. Todos os campos da planificação publicada ficam visíveis aos alunos com inscrição e contexto ativos. Guardar uma revisão publicada atualiza imediatamente o conteúdo consultado pelos alunos. O arquivo retira a planificação das listas e do detalhe acessível aos alunos.

O aluno encontra a área Planificações no menu e em cada disciplina da turma. Só consulta planificações publicadas do contexto autorizado, sem ações de escrita. A pesquisa abrange título, objetivos, conteúdo e recursos; turma, disciplina e publicação são filtros reais, aplicados no servidor antes da contagem e paginação. A abertura pela disciplina inicia os filtros correspondentes, visíveis e ajustáveis no formulário de pesquisa.

## API e compatibilidade

Base: `/api/v1/learning/lesson-plans`.

- `GET ?academicYear=2026%2F2027&page=1&pageSize=30&search=texto&classId=2&unitId=3&isPublished=true`: lista autorizada e total filtrado; filtros opcionais.
- `GET /{id}`: detalhe autorizado e atual.
- `POST`: criação com `clientId` estável; `isPublished` opcional, por omissão `false`.
- `PUT /{id}`: revisão por `rowVersion`; `isPublished` opcional e anulável. Omissão ou `null` conserva a publicação existente, permitindo clientes anteriores.
- `POST /{id}/archive`: arquivo por `rowVersion`.

Os pedidos privados conservam o cálculo histórico do hash de criação para permitir repetir pedidos anteriores à introdução da publicação. Um pedido com a mesma chave e conteúdo diferente é rejeitado. As guardas de escrita e transação continuam a exigir professor proprietário e contexto ativo.

## Recuperação no site

Lista, detalhe e formulário são vistas distintas. A linha inteira abre o detalhe; o menu de ações é independente. O formulário conserva campos após erro ou conflito. Num conflito, o professor consulta a versão atual e decide explicitamente guardar os campos locais sobre essa versão. Uma criação sem confirmação mantém a chave e o corpo imutáveis para repetição. Uma revisão incerta também congela o pedido; a repetição consulta primeiro a versão atual para reconhecer um resultado já guardado.

Envios ou resultados incertos bloqueiam a navegação e a mudança de conta. Alterações por descartar pedem confirmação; o arquivo também pede confirmação. Os pedidos de leitura são cancelados quando termina a sessão e as respostas antigas não substituem dados de outra conta.

Publicar ou retirar publicação pelo menu usa a mesma recuperação do formulário. Se a resposta se perder, o formulário apresenta o estado pretendido com os dados bloqueados e a confirmação pendente; confirmar o pedido consulta o servidor antes de repetir a revisão, evitando um segundo envio quando o primeiro já ficou guardado.

## Migração

`20261211211527_PublishLessonPlans`, gerada com EF Core, acrescenta apenas `learning_lesson_plan.is_published` (`tinyint(1) NOT NULL DEFAULT false`). As linhas legadas permanecem privadas e conservam os campos, versões e chaves. A migração deve ser revista e aplicada através do processo de entrega existente; não foi aplicada online nesta alteração.

## Verificação

`LessonPlanHttpTests` cobre criação privada, repetição anterior à publicação, concorrência, atribuição ativa e isolamento. `LessonPlanPublicationTests` cobre publicação/retirada, revisão por cliente anterior, filtros antes da paginação, detalhe autorizado e aluno sem escrita. `MySqlLessonPlanTests` insere uma planificação no esquema anterior e verifica preservação ao migrar, além da concorrência real. Os testes Web de `LearningWorkspaceTests` verificam preservação de campos em conflito, revisão explícita, repetição imutável, confirmações, navegação e recuperação de criação.
