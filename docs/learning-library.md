# Biblioteca de materiais

O professor cria materiais no contexto de uma atribuição letiva ativa. A lista permite pesquisar o título e o conteúdo e filtrar turma, disciplina e publicação. A API aplica estes critérios antes de contar e paginar os resultados. O aluno consulta apenas materiais publicados dos contextos em que mantém uma inscrição ativa.

A linha inteira abre o detalhe. O detalhe apresenta o texto, a ligação HTTPS e o anexo privado, quando existe. O professor pode editar a informação, escolher publicar ou retirar a publicação e arquivar o material. Os alunos não recebem ações de escrita.

O anexo conserva a autorização em cada transferência: não existe uma ligação pública de armazenamento. Mantêm-se um ficheiro por material, 10 MiB por ficheiro e a quota institucional partilhada de 100 MiB. A gestão do anexo só fica disponível depois de guardar a informação do material.

Durante uma gravação ou transferência, a interface impede a saída que faria perder a operação. Se a resposta a uma atualização se perder, conserva o pedido original e consulta o detalhe antes de repetir: reconhece a versão já gravada ou apresenta um conflito, sem substituir silenciosamente uma edição concorrente. Os campos locais são mantidos após erros; carregar a versão atual exige confirmação de descarte.

Endpoints: `GET /api/v1/learning/materials` com filtros `academicYear`, `search`, `classId`, `unitId`, `published`, `page` e `pageSize`; `GET /api/v1/learning/materials/{id}` para o detalhe autorizado. Os endpoints de escrita e de ficheiro existentes mantêm os controlos de versão e instituição.

Validação deste incremento: testes HTTP de pesquisa e visibilidade, cliente HTTP com filtros escapados e recuperação Web de resposta perdida, conflito e paginação. A migração de publicação pertence às planificações; os materiais não exigem uma nova migração.
