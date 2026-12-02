# Tema escuro e ícones de aparência — 01/12/2026

## Pedido e causa

O utilizador identificou problemas no modo escuro e pediu um ícone em vez do
seletor com texto visível. As regras genéricas de preferences.css e os tokens
verdes antigos prevaleciam em partes do login e removiam a diferenciação das
secções públicas. Mensagens recebidas tinham texto escuro sobre fundo escuro;
conteúdos de eventos exigiam cores explícitas consistentes com os fundos claros.

## Alterações

- Paleta final pública corrige superfícies, bordas, eventos, mensagens,
  amostras e detalhes. Tokens escuros no #app unificam login e rodapé.
- preferences.js cria o ícone público e sincroniza o estado visual com
  preferências guardadas, alterações do sistema e outros separadores.
- AppearanceControls.razor aplica o mesmo ícone ao login e aos quatro painéis.
  O seletor nativo permanece acessível por teclado/leitor de ecrã, com alvo de
  44px e opções Automático, Claro e Escuro. Sem bibliotecas novas.
- Preferências públicas fora da navegação recolhida, sempre visíveis no móvel.
- URLs dos recursos alterados com versão; servidor local não devolve 304 nem
  permite cache de recursos, evitando reutilização da implementação antiga.
- Não altera logótipos, conteúdos, planos, API, autenticação ou dados reais.

## Verificação

- Três testes JavaScript passaram após falharem antes da implementação: seleção
  e ícone, automático e sistema, sincronização entre separadores/armazenamento
  indisponível.
- Sete testes Python passaram; o novo teste de cache falhou antes da correção.
- Dezassete testes Web passaram; pacote Release gerado com --no-restore.
- Navegador integrado no layout móvel de 680px: ícones, três opções, navegação
  para login, secções distintas e eventos/mensagens com cores legíveis; sem
  deslocamento horizontal. Sem erros de consola no login.
- Não houve entrada numa conta real, publicação online ou alteração da API.
  Pré-visualização permanece em http://127.0.0.1:57643/.

Impeccable aplicado a partir de DESIGN.md e referências locais; carregador
automático indisponível por falta de acesso à pasta de cache do motor. Sem
instalação ou dependências adicionais para resolver a tarefa.
