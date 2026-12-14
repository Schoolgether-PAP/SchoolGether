# Tarefas da turma e contas guardadas

Continuação local de 13/12/2026, depois de o utilizador pedir continuar a prioridade proposta: corrigir login e ligar tarefas ao detalhe das turmas.

## Percurso das turmas

No detalhe de uma turma, Tarefas abre o espaço existente com o ano e a turma fixos. A lista pede `classId` ao servidor; a contagem e a paginação são da turma, sem filtrar só os resultados já recebidos. Disciplinas e contextos de criação são reconstruídos a partir dos contextos autorizados atuais e restringidos à turma/curso/ano. Com uma única disciplina, a criação seleciona-a; sem contextos atuais, não abre criação. Professores continuam limitados às próprias tarefas; alunos, às publicadas dos seus contextos.

«Voltar à turma» passa pela guarda de rascunhos/ficheiros/pedidos pendentes. O detalhe da turma volta a consultar os contextos: se o acesso foi retirado, não restaura a seleção antiga e apresenta a indisponibilidade. O menu geral Tarefas sai do filtro da turma depois da mesma guarda e recria o componente. Atividade e outros destinos gerais conservam o comportamento anterior.

O separador Publicações, que apenas mostrava indisponibilidade, foi retirado. Não foi implementado um mural nesta entrega. Materiais e planificações conservam os seus percursos anteriores.

## API

GET `/api/v1/coursework?academicYear=2026%2F2027&classId=2&page=1&pageSize=30`. `classId` é opcional e deve ser positivo; 0/negativo devolve 400. Turma desconhecida, sem autorização ou de outra instituição produz lista vazia. O serviço restringe os contextos autorizados antes do armazenamento; o armazenamento existente aplica a expressão antes de Count/Skip/Take. Sem alteração de esquema, interface de armazenamento, persistência ou migrações.

O cliente HTTP acrescenta `int? classId = null` depois do CancellationToken opcional, preservando chamadas posicionais existentes.

## Login

O estilo do título grande passa a aplicar-se apenas à apresentação do produto. «Contas neste navegador» tem estilo próprio de título secundário; contas usam linhas com nome, endereço quando diferente do nome, papel e ação. Evita repetir o mesmo e-mail quando a conta de demonstração o usa também como nome. Estilos usam os temas existentes, quebra de endereços longos e uma coluna em ecrãs estreitos.

Trocar e Entrar novamente ficam desativados durante autenticação; Reenter também rejeita invocações pendentes enquanto busy, sem substituir credenciais em envio. A funcionalidade de contas guardadas continua; as contas fictícias são apenas da fixture auxiliar.

## Verificação e limites

- 49 testes Web focados aprovados: navegação real do painel, filtro/contexto de criação, regresso à mesma turma, acesso retirado, menu geral/remontagem, rascunhos/ficheiros, login e regressões de Atividade/guardas existentes.
- 11 testes HTTP Coursework e 5 ApiClient aprovados. Quatro cenários MySQL opt-in ignorados nesta execução; não foi repetido MySQL porque o armazenamento/esquema/expressão SQL não mudou. O percurso SQLite real confirma duas turmas e mais de 30 tarefas, limites SQL, totais, segunda página, autorização, papéis, outros inquilinos e IDs inválidos.
- Revisão independente sem problemas introduzidos identificados; Web Release e auxiliar de demonstração compilados.
- Nova demonstração em http://127.0.0.1:63468/app/?view=area, API temporária 63466, duas turmas fictícias; inicialização confirmou 5 tarefas da turma A e 1 da B para o professor. Demonstração anterior 63464/API63462 preservada.
- Verificação visual em navegador, temas e larguras continua pendente devido ao bloqueio CUA já comunicado. Não foi tentado outro canal para contornar a restrição; testes de renderização não certificam aparência ou responsividade.
- Sem publicação online, commit, push, novas dependências ou migrações. Avisos de dependências anteriores continuam pendentes de revisão antes de alojamento/publicação.

Evidência em `C:/PAP/artifacts/classroom-task-links-20261213`: requisitos, logs RED/GREEN, `web-tests-final.log`, `backend-report.md`, `review.md`, `web-release.log`, `demo-build.log` e `delivery-notes.md`.

Próximo avanço funcional: pesquisa por título e filtros por estado nas tarefas, com contagens/paginação no servidor e distinção dos estados do aluno/professor. Confirmar as escolhas concretas com o utilizador antes de consolidar esse próximo ecrã.
