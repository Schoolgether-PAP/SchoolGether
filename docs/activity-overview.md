# Atividade

Implementação local de 13/12/2026, selecionada pelo utilizador como prioridade. Disponível no menu de professor/aluno. Turmas mantém-se como entrada inicial.

O aluno consulta tarefas publicadas por entregar (incluindo rascunhos próprios e atrasos), avaliações e comentários de entregas próprias. Nota zero é um resultado válido. O professor consulta próximos prazos publicados e entregas por avaliar: com escala é necessária nota/menção; sem escala é necessário comentário não vazio. Só contam alunos atualmente elegíveis no contexto académico. Um comentário em tarefa com escala já aparece ao aluno, mas não conclui a avaliação docente.

O ano letivo filtra as tarefas. O calendário é independente e mostra eventos publicados de hoje até ao fim do sexto dia seguinte, em Europe/Lisbon, incluindo eventos em curso. Contagens reais, seis linhas por grupo e ligação explícita «Ir para Tarefas», que abre a listagem geral do ano; não é uma lista filtrada pelo estado.

Clique em qualquer parte da linha abre o detalhe por nova consulta autorizada. A tarefa não precisa de estar na primeira página. O evento abre no seu intervalo do calendário. Não são transportadas respostas privadas na navegação.

Atualizar recarrega os dois grupos. Falhas independentes não se tornam contagens zero. Últimos dados confirmados do mesmo ano/conta podem continuar visíveis com aviso; mudar de ano limpa as tarefas. Mudar de conta cancela pedidos e limpa os grupos. Respostas e cliques pendentes do ciclo anterior não repõem dados nem navegam, inclusive quando um componente de lista é reutilizado.

## Contrato e persistência

GET autenticado `/api/v1/coursework/activity?academicYear=2026%2F2027`, apenas Teacher/Student. `CourseworkActivityResponse` contém timestamp, contagens completas e listas limitadas em SQL. Cada item contém contexto, prazo, estado e a escala completa; não contém respostas, anexos nem nomes de colegas. O módulo Coursework usa interfaces de Academic para os contextos e a elegibilidade, sem ler as tabelas académicas diretamente. Sem tabelas/migrações ou dependências novas.

Totais e listas são um retrato de leitura sem transação de snapshot; alterações simultâneas podem mudar os resultados entre consultas. O detalhe autorizado continua a autoridade. Não existe estado lido/não lido, push, rubrica nem avaliação em lote nesta entrega. MAUI e publicação online fora desta etapa.

## Verificação desta entrega

- 30 testes Web focados: resumo professor/aluno, zero, falhas parciais, dados anteriores, troca de ano/conta, callbacks antigos e reutilização da lista, detalhe fora da primeira página/inexistente e evento no seu intervalo.
- 8 testes HTTP Coursework e 4 de cliente HTTP aprovados. Quatro cenários MySQL opt-in não executaram na suite geral; o novo cenário Atividade foi depois executado separadamente: 1 aprovado, 0 ignorados, Oracle MySQL 8 temporário com remoção da instância/dados.
- A consulta real MySQL confirmou GroupBy, left join, totais superiores a seis, ordenação, autorização e isolamento, avaliação zero/menções/comentário, retirada da matrícula e contas bloqueadas/inativas. Testes também verificam a projeção SQL sem enunciados/respostas.
- Web Release preparada e revisão independente sem achados acionáveis restantes.
- Demonstração local com dados fictícios em http://127.0.0.1:63464/app/?view=area. Inicialização da API confirmou aluno: 2 pendentes/1 atraso/1 resultado; professor: 2 próximos prazos/1 entrega por avaliar. A base desta demonstração é temporária e reinicia com o processo.
- **Verificação visual pendente:** a ferramenta CUA recusou observar o URL local por política de acesso. Não foi usada alternativa de automação para contornar o bloqueio. Não foi demonstrado o comportamento visual em computador/telemóvel/temas nesta entrega.

Evidência em `C:/PAP/artifacts/activity-overview-20261213`: `web-tests-final.log`, `backend-report.md`, `backend-mysql-final.log`, `activity-review.md`, `web-release-final.log` e `delivery-notes.md`. As dependências não foram atualizadas nem foi repetida a auditoria de segurança nesta entrega; os avisos identificados na continuação anterior continuam como revisão técnica pendente antes de alojamento/publicação.

Próximo passo: verificar a nova área no navegador em computador/telemóvel e temas assim que o acesso local da ferramenta estiver disponível; depois rever os avisos de dependências já identificados antes de preparar alojamento de teste.
