# Ecrã de criação de tarefas

Pedido: usar o layout da imagem Professor — Nova tarefa@1x.png. Implementados cabeçalho de ações, detalhes com contadores, prazo/zona horária, anexo e escala existentes, estado de publicação e resumo pré-visualizado. Não foram simulados autosave/agendamento/notificações/rubricas/rich text, nem aumentado o limite de ficheiros para os 20 MB ilustrados (mantém 10 MB aprovados).

Guardar rascunho deixa o editor aberto com ID/versão confirmados. Anexo e avaliação ficam disponíveis depois de guardar. Publicação bloqueada se existem detalhes/avaliação/anexos por confirmar. Uma resposta perdida de publicação mantém guarda de navegação e permite confirmar por leitura antes de repetir. O editor continua protegido por conta/geração/contextos.

Revisão independente encontrou dois casos corrigidos: versão nova de ficheiro/escala não pode adotar silenciosamente alterações de conteúdo noutro separador; agora editorConflict bloqueia gravação/publicação até ReloadEditor explícito. Editar detalhes enquanto a escala estava suja bloqueava ambos os editores; agora Guardar/Cancelar da escala continuam disponíveis. Revisor confirmou ambas as correções sem novos achados relevantes.

Validação: 43 testes Web focados (CourseworkWorkspaceTests, ClassroomTaskNavigationTests, ExistingEditorAccountGuardTests, CourseworkAssessment), zero falhas. Testes novos para guardar conservando editor, confirmação de publicação perdida, versões de ficheiro/escala mantendo detalhes locais, conflito externo com recusa/aceitação de reload. Release aprovado e diff --check sem erros. Backend/BD/contratos/dependências inalterados nesta entrega.

Artefactos: C:/PAP/artifacts/task-editor-20261213. Demonstração estática atualizada em http://127.0.0.1:63472/app/?view=area, com API 63470 preservada (PID 24896) e servidor Web 9460. Versões anteriores preservadas. Sem publicação online; inspeção visual pendente por bloqueio anterior da ferramenta CUA, sem tentar contorná-lo.
