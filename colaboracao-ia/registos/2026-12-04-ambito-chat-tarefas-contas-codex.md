# Chat, tarefas e contas — definição de âmbito

## Pedido e estado

O utilizador respondeu às perguntas pendentes: funcionalidades completas de Chat e Tarefas e várias sessões abertas para troca de contas. A proposta concreta está em docs/superpowers/specs/2026-12-04-chat-tasks-multiple-accounts-design.md; ainda requer aprovação do comportamento proposto, conforme a skill brainstorming. Nenhum código de produto foi alterado nesta etapa.

## Análise

Lidos AGENTS.md, colaboracao-ia/INSTRUCOES.md, AGENTES.md e SEGURANCA.md. Confirmados placeholders em MemberWorkspace.razor e a sessão única em Shared/SchoolGether.ApiClient/Identity/IdentitySession.cs. AcademicAssignment corresponde a atribuições académicas, não tarefas de alunos. A API já usa escopos de escrita, isolamento EF e contextos de aprendizagem que devem ser preservados.

## Verificação e próximo passo

Revisão do documento por um agente independente concluída: não identificou questões materiais em falta para planear. Leitura de coerência e git diff --check sem erros (documentos novos revistos diretamente). Sem compilações/testes de produto por se tratar de documentação. Não houve migração ou publicação. Próximo passo: aprovação do âmbito concreto, plano de implementação e execução incremental com testes focados.
