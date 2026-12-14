# Painéis profissionais — 10/12/2026

Aplicada a referência de quatro PNG aos quatro perfis, por CSS exclusivo dos painéis, e reorganizadas lista/detalhe de tarefas. Mantidos API, contratos, isolamento, paginação, proteção de pedidos pendentes e avaliação anterior. DESIGN.md e plano atualizados.

Validação: Web build sem erros/avisos; 77 testes Web aprovados; publish Release --no-restore exit 0; revisão independente sem bloqueadores. Verificação local com professor, aluno, administrador institucional/global, temas claro/escuro e 1440/390px. Corrigidos títulos apertados e sobreposição do cabeçalho global móvel escuro. Verificadas turmas, tarefas, materiais, chat e calendário; avaliação zero e feedback permanecem visíveis.

Demonstração: http://127.0.0.1:63454/app/?view=area. Pacote temporário e provas PNG em C:/PAP/artifacts/panel-design-20261210. API SQLite temporária em 63452, apenas contas fictícias de IdentityFactory. Sem commit/push/publicação nem alteração da base online.

Limite: Adicionar conta devolveu HTTP400 na demonstração; entradas individuais dos quatro perfis funcionam. Registado para diagnóstico separado. A pesquisa global de tarefas, contagens/estados, rubricas e devolução em lote ilustrados não foram simulados. A aplicação conserva as funcionalidades reais.

Próximo: aprovação visual e diagnóstico de Adicionar conta antes de futura publicação.
