# Ecrã de criação de tarefas

Pedido: aplicar a imagem Professor — Nova tarefa@1x. Manter shell, temas, autorização, API e regras existentes. Detalhes/anexo/avaliação à esquerda; prazo/publicação/pré-visualização à direita. Cabeçalho com voltar/cancelar, guardar rascunho e publicar tarefa após guardar. Campos reais, contadores e zona horária real. Sem simular autosave, notificações, agendamento, rich text ou rubricas. Limite de ficheiros continua 10 MB e quota institucional 100 MB.

1. Testar ciclo: guardar criação conserva editor aberto, ID/versão confirmados, rascunho limpo; publicação impedida antes de guardar ou com alterações/anexos/escala pendentes; atualização de ficheiro/escala preserva campos; resposta perdida de publicação confirma por leitura antes de repetir.
2. Separar métodos de editor em partial CourseworkWorkspace.Editor.cs; integrar ficheiro e escala existentes após criação confirmada. Manter chave idempotente de criação/conta e guardas de saída. Não aninhar formulários.
3. Compor ecrã responsivo e recursos PT. Usar controlos existentes; não apresentar opções sem backend. Desktop duas colunas, uma coluna no móvel; reusar tokens.
4. Testes Web focados, Release, revisão independente e atualizar demonstração local. Inspeção visual pendente pelo bloqueio CUA já registado. Sem publicação online.
