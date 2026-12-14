# Planificações, materiais e calendário

Pedido de 11/12: refazer e desenvolver as três áreas do site. Decisão do utilizador: o professor escolhe se publica a planificação para os alunos. A referência visual é a dos painéis profissionais já fornecida, com clique na linha inteira.

## Planificações

Criar/editar/arquivar planificações com objetivos, conteúdo, recursos, data e contexto académico autorizado. Privadas por omissão; opção explícita de publicação e retirada para alunos do contexto ativo. A publicação torna visíveis os campos da planificação; guardar alterações numa publicada atualiza o conteúdo visível. Legadas permanecem privadas. Aluno apenas consulta publicadas, sem escrita. Professor vê/escreve apenas as próprias. Administração não recebe acesso pedagógico adicional. Pesquisa e filtros de turma/disciplina/publicação antes da paginação. Formulário dedicado e detalhe legível; confirmar descarte e arquivo; conservar campos em erro e conflitos, congelar criação incerta, bloquear navegação/conta durante envio. Migração EF aditiva e compatibilidade de clientes anteriores.

## Materiais

Biblioteca com pesquisa e filtros reais por contexto/publicação, título e conteúdo, antes da paginação. Professor cria/edita/publica/retira/arquiva os seus materiais; aluno consulta apenas publicados do seu contexto. Detalhe separado e acessível com texto, ligação HTTPS e anexo privado já implementado. Preservar limite de um anexo, 10 MiB e quota institucional partilhada de 100 MiB, versões e recuperação de pedidos. Formulário dedicado; confirmação ao descartar ou arquivar; erros claros, estados vazio/carregamento e adaptação móvel. Não introduzir novos formatos nem armazenamento público.

## Calendário

Vistas reais de mês e semana com grelha de dias e agenda do dia selecionado, navegação e Hoje. Eventos abrangem todos os dias com que se sobrepõem, incluindo eventos de vários dias. Carregar o intervalo completo por paginação sem apresentar uma página parcial como calendário completo. Professor propõe eventos e gere as próprias propostas pendentes; administrador institucional publica/aprova/rejeita/cancela; aluno só consulta publicados. Formulários e detalhe dedicados, estados identificados, datas Europe/Lisbon, validação de duração e horas de mudança de fuso. Preservar autorização, idempotência e versões existentes. Impedir perda silenciosa de formulário/resultado incerto ao navegar, mudar conta ou período. Sem recorrência, convites externos ou sincronização Google/Outlook nesta entrega.

## Entrega

.NET 10 e arquitetura atual, recursos PT, sem dependências novas. Verificação de isolamento, publicação/retirada de planificações, filtros/paginação, recuperação e calendário. Compilar API/Web, verificar migração temporária e demonstração fictícia desktop/móvel. Sem publicação ou migração online, sem commit/push. Atualizar documentação e estado. A app MAUI fica fora desta entrega do site.
