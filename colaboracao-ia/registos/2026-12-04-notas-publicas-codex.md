# Notas da versão 2 e páginas institucionais — 04/12/2026

## Aprovação e âmbito
O utilizador reviu a demonstração local em http://127.0.0.1:63441/ e autorizou o envio para GitHub. Acrescentou a remoção de Serviços do cabeçalho durante a preparação da publicação.

- Cabeçalho público sem pesquisa e sem Serviços; botão Entrar visível, inclusive no telemóvel.
- Chamadas à ação destacadas, incluindo Conheça a SchoolGether e Entrar na plataforma nos recursos. Removido o parágrafo introdutório selecionado.
- Planos com o mesmo fundo; contraste do título do carrossel corrigido no tema escuro; removida a nota sob o carrossel. A privacidade conserva a indicação de marcas conceptuais, sem apresentar estas escolas como clientes reais.
- Sobre nós e Contacto usam a navegação, tipografia, cores, botões e rodapé da versão 2. Conteúdo institucional conservado. Privacidade também partilha o cabeçalho.
- public-pages.css contém os ajustes comuns; public-contact.js conserva a preparação de e-mail via mailto, sem envio automático nem novo serviço de contacto.
- Apenas site institucional; não altera API, base de dados nem binários da app.

## Verificação
Web Release sem avisos/erros. Chromium: 18 vistas (390/1191/1920px, três páginas, claro/escuro), sem erros, overflow ou imagens falhadas. Verificados fundos iguais dos planos, ausência de pesquisa/Serviços, Entrar visível, menu móvel e preparação de e-mail sem envio. Inspeção visual da demonstração aprovada incluiu a correção das cores herdadas do CTA/rodapé e a proporção da imagem da empresa.

## Estado
Revisão independente e publicação em preparação. Evidência local: C:/PAP/artifacts/homepage-notes-preview-20261204/. Publicar apenas após revisão e CI, preservando appSourceCommit separado. Sem merge automático.

Revisão independente: atualizada a privacidade para retirar a descrição da pesquisa removida, mantendo a informação sobre preferências de tema. Nenhuma regressão de lógica ou caminhos identificada na revisão estática.

