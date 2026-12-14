# Modelo 5 integrado na interface Web — 01/12/2026

## Pedido e decisões

O utilizador escolheu o modelo 5 da segunda série de propostas e pediu a adaptação aos painéis reais, respeitando as funções de cada perfil. Mantêm-se a arquitetura, permissões e dados existentes. Site institucional: apenas logótipo do produto e paleta, preservando a SaguiLearn como empresa.

Paleta: #503465, #9475B5, #D9C7EB, #AACE91, #63903B. Logótipo copiado integralmente do ficheiro fornecido; não foi redesenhado nem enviado para um serviço externo.

## Alterações

- Folha final `teams-workspace.css` para os painéis de administrador global, instituição, professor e aluno, com menus recolhíveis, temas, divisórias e área útil ampla.
- Classes autorizadas agrupadas por curso/turma/ano, sem duplicação de disciplinas; detalhe abre a partir dos cartões.
- Contexto preferido nas novas planificações/materiais sem substituir a recuperação de pedidos pendentes. A listagem permanece global ao ano e esta distinção está explicada na interface.
- Entradas de chat, atividade e tarefas nos membros; estados explícitos de indisponibilidade. Sem simulação de envio, entregas ou persistência local de conteúdos.
- Identidade pública atualizada em início/empresa/contactos, com a mesma estrutura e conteúdos; imagem do produto atualizada também na entrada e no resumo institucional.

## Verificação

- TDD: testes iniciais da navegação por turma falharam por ausência de ClassroomDirectory; implementada a seleção/grupamento e aprovados três testes. Quatro casos de PreferredContext falharam antes da implementação e passaram depois.
- Suite Web completa: 17 aprovados. Compilação Release Web: 0 avisos, 0 erros.
- Pacote de publicação gerado com o script existente e `--no-restore`, usando dependências já disponíveis. A tentativa inicial de restore ficou limitada pelo acesso ao NuGet.Config do ambiente; não foram alteradas dependências.
- Browser: Blazor real compilado, login e API substituídos por respostas HTTP controladas. Quatro perfis em claro/escuro e 390px, seleção de turma, ação de materiais e pré-seleção da disciplina, ausência de planificações no aluno e estados de chat/tarefas. Sem chamadas de escrita à base real, sem novas contas, sem credenciais de produção.
- Páginas públicas início/empresa/contactos verificadas em claro/escuro/móvel; ausência de deslocamento horizontal. Estrutura/textos preservados por comparação com a base, excetuando imagens, stylesheet e cor do tema.
- Revisão independente não encontrou problemas importantes de autorização, contextos ou recuperação de pedidos; referências residuais ao logótipo e espaços finais foram corrigidos. Ajustes visuais adicionais no menu e grelha de indicadores feitos após renderização.

## Limites e continuidade

Não há alterações da API, migrações ou publicação de backend. Chat escolar, tarefas/entregas/feedback, publicações e notificações requerem implementação própria; não os considerar funcionais por aparecerem no menu. Suporte e calendário preservam os serviços existentes.

Artefactos locais de verificação: `C:/PAP/artifacts/teams-model-5-20261201/`. Não os enviar para o repositório, pois contêm os dados ilustrativos usados pela verificação. Enviar apenas código, testes e documentação desta entrega. Publicação online é uma etapa separada do envio do ramo/PR.
