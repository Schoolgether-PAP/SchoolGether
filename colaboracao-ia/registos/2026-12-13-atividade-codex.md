# Atividade — 13/12/2026

Utilizador escolheu Atividade como prioridade: resumo de tarefas, prazos, avaliações e eventos, mantendo o design aprovado e abertura por clique na linha.

Implementados endpoint/projeção SQL de Coursework e cliente tipado, resumo Web por papel/ano, calendário de sete dias em Lisboa e acesso direto autorizado aos detalhes. Totais sobre todos os registos elegíveis; seis linhas por grupo; matrícula/conta ativa e isolamento por instituição/docente/aluno. Escalas completas, incluindo zero, mínimo negativo, precisão e menções. Contagem de avaliações pendentes distingue escala de comentário simples.

Respostas, erros e ações antigas protegidos por ciclo de conta/ano. A revisão independente encontrou callback antigo que podia navegar após troca; teste real de OnOpen reproduziu a falha. Corrigidos o ciclo capturado, as chaves dos grupos e o callback capturado no componente reutilizado; teste adicional reproduziu e confirmou a correção da reutilização.

Verificados 30 testes Web, 8 HTTP Coursework e 4 cliente; MySQL 8 temporário: cenário Atividade executado/aprovado e limpo. Web Release preparada. Revisão final sem achados acionáveis. Não repetidas suites de plataformas não afetadas.

Demonstração atual em http://127.0.0.1:63464/app/?view=area, API 63462, dados/contas fictícios e base temporária. Processos iniciados nesta entrega: API PID 2640, frontend PID 19636 (identificadores apenas desta sessão). Artefactos em C:/PAP/artifacts/activity-overview-20261213. Pacote preparado com estrutura /app/ e configuração local apenas nos artefactos.

Limite: CUA recusou acesso ao URL local por política; sem inspeção visual nem screenshots desta entrega. Verificar computador/telemóvel/temas quando a ferramenta permitir. Sem publicação, alteração da base online, commit, push, migração ou novas dependências. Auditoria/atualização dos avisos NuGet anteriores ainda pendente antes de alojamento de teste; o restore auxiliar com cache local não equivale a uma auditoria de segurança.

Detalhes: docs/activity-overview.md; plano/spec em docs/superpowers; relatórios e logs nos artefactos.
