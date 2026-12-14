# Planificações, materiais e calendário — 12/12/2026

Pedido: refazer estas três áreas do site. Decisão do utilizador: o professor escolhe se publica a planificação para os alunos.

- Planificações privadas por omissão; publicação/retirada explícitas, campos consultáveis pelos alunos com contexto ativo, pesquisa e filtros antes de paginar. Migração EF aditiva `20261211211527_PublishLessonPlans`, mantendo as linhas antigas privadas e a compatibilidade das criações anteriores.
- Materiais com biblioteca, pesquisa e filtros no servidor, detalhe/formulário dedicados e clique em toda a linha. Mantidos os anexos privados, um ficheiro de 10 MiB e quota institucional partilhada de 100 MiB. Aluno apenas consulta publicados.
- Calendário mensal/semanal real, Hoje, agenda do dia e detalhe. Todos os resultados do intervalo são carregados; falhas não apresentam uma página parcial como calendário completo. Sobreposição de vários dias, fim exclusivo e Europe/Lisbon. Professor propõe; administrador publica/aprova/rejeita/cancela; aluno consulta publicados.
- Guardas de rascunho/operação incerta nas áreas e nas mudanças de conta. Pedidos imutáveis e leitura de reconciliação após resposta perdida. Corrigidos o HTTP 408, falhas de reconciliação, respostas de contas anteriores e uma colisão das chaves dos filtros que só surgiu ao renderizar o calendário.

Verificação final: 115 testes Web passaram; 11 testes focados de clientes HTTP passaram. Testes HTTP das áreas e MySQL temporário de planificações/calendário aprovados (um cenário real por módulo). Web Release preparada e API compilada. Revisões independentes sem achados acionáveis restantes após as correções. Não foram repetidas suites de módulos alheios à alteração.

No navegador, com dados fictícios: criação privada de planificação, visibilidade seletiva para aluno, pesquisa e anexo dos materiais, criação/retirada de publicação de material, mês/semana e evento de vários dias. Proposta docente confirmada como publicada no painel institucional e consultável pelo aluno sem escrita. Temas claro/escuro e vista de 390 px verificados. A confirmação nativa de aprovação bloqueou o controlo automático daquele separador; o resultado foi confirmado num separador novo. A preferência de tema e o tamanho foram repostos.

Demonstração atual: http://127.0.0.1:63464/app/?view=area, API fictícia na porta 63462. Evidência e relatórios em `C:/PAP/artifacts/learning-calendar-rebuild-20261211/`, incluindo `delivery-notes.md`, `final-review.md` e `calendario-final-desktop.png`.

Sem commit/push, publicação ou migração online. A app MAUI fica fora desta entrega. A paginação não oferece fotografia transacional de todas as páginas. O projeto auxiliar da demonstração indicou avisos de segurança em dependências transitivas preexistentes; rever as versões de Identity/Cryptography indicadas no registo de entrega antes de publicar online. Próximo passo: preparar a instalação em alojamento de teste, incluindo migração, configuração privada dos ficheiros e revisão das dependências.
