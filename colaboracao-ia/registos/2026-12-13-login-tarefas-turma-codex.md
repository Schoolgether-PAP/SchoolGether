# Login e tarefas da turma — 13/12/2026

Pedido: continuar o desenvolvimento após prioridade proposta de corrigir login e integrar tarefas nas turmas. Referência/decisões detalhadas em docs/classroom-coursework.md e requisitos nos artefactos.

Corrigida a regra CSS demasiado ampla de h2 no login; contas guardadas têm título e linhas próprios, sem repetir o endereço quando é também o nome. Ações desativadas durante envio e reautenticação protegida no método. A troca de contas permanece; sem credenciais de teste nos clientes.

Tarefas do detalhe da turma navegam para espaço existente com filtro real classId/ano, cabeçalho contextual e Voltar à turma. API filtra contextos autorizados antes de SQL contar/paginar; valida classId positivo. Cliente preserva posição de CancellationToken. Contextos de criação só da turma; saída respeita rascunhos/pedidos/ficheiros. Regresso refaz autorização; menu Tarefas remove filtro após guarda e remonta componente. Publicações indisponível retirado, sem simular mural.

RED observado para filtro HTTP/IDs, seleção de conta durante busy, PreferredClass inexistente e navegação geral que conservava o componente filtrado. Final: 49 Web, 11 HTTP Coursework e 5 ApiClient aprovados; 4 MySQL opt-in ignorados. Persistência/esquema/expressão SQL inalterados; MySQL não repetido. Revisão independente sem achados introduzidos pendentes. Release preparada sem publicação.

Nova fixture local 63468 (API63466), artefactos C:/PAP/artifacts/classroom-task-links-20261213. Duas turmas confirmadas por consultas no arranque (A5/B1 tarefas docentes). Anterior63464/API63462 intacta, sem terminar processos nem apagar a base fictícia anterior. Processos iniciados nesta sessão: API22900 e frontend3828; verificar identidade antes de gerir PIDs em outra sessão.

Não foi tentada nova observação por navegador ou outro canal para contornar o bloqueio CUA anterior. Aparência em claro/escuro/móvel continua por verificar. Sem commit/push/migração/base online/deps novas; auditoria dos avisos anteriores ainda pendente. Próximo: validar aparência quando acesso disponível; funcionalmente, pesquisa/filtros por estado das tarefas.
