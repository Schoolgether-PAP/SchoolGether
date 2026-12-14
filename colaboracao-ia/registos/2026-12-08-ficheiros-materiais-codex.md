# Ficheiros privados nos materiais — 08/12/2026

## Pedido e âmbito

O utilizador autorizou começar a aplicar as funcionalidades pendentes e aprovou PDF/Word/Excel/PowerPoint/imagens, 10 MB por ficheiro e 100 MB por instituição. Primeiro incremento: anexos nos materiais docentes, na API e no site existentes. Formatos Office modernos, um anexo imutável por material; preservar arquivo/histórico e permissões académicas. Sem cobranças reais, novos ecrãs MAUI, publicação ou migrações de produção.

## Implementação

Metadados opcionais no material e migração EF, armazenamento privado, validação por assinatura/estrutura, limite real de bytes, quota transacional com leitura atual no MySQL, envio multipart, download autenticado, idempotência e recuperação de resposta incerta. Cliente Web com seleção/envio/descarga e bloqueio das ações que perderiam uma operação pendente. Funcionalidade desativada por omissão, anunciada pelo servidor à interface. Reconciliação local explícita de ficheiros órfãos, com a API parada.

## Revisão

Revisão independente pela skill `requesting-code-review`: corrigidos limites de descompressão e validação XML de documentos Office, paginação durante envio incerto e limpeza após rollback. Segunda revisão estática sem novos bloqueadores. O alerta inicial sobre outro docente foi retirado após confirmar o filtro global; acrescentaram-se predicado explícito e teste de coatribuição.

## Verificação

- Web Release e API Release sem erros nem avisos.
- 107 testes ApiClient e 72 Web aprovados; 2 testes de domínio focados no anexo.
- 17 testes HTTP/armazenamento de materiais aprovados, incluindo as regressões ZIP inicialmente vermelhas.
- MySQL temporário: cenário final aprovado com preservação de um material da migração anterior, quota concorrente entre dois docentes, arquivo, acesso privado e reconciliação. Evidência privada em `C:/PAP/artifacts/material-files-20261208/mysql-legacy-final/`.
- Modelo EF sem alterações pendentes após a migração `20261208170147_LearningMaterialFiles`.
- A primeira tentativa MySQL foi limitada pelo sandbox; foi repetida com acesso autorizado à configuração local. Um ensaio inicial com dois métodos a semear a mesma base falhou por contas duplicadas; os cenários foram separados em instâncias temporárias. Não representam falhas do percurso final nem publicação.

## Continuidade

Ler `docs/learning-material-files.md`. Próximas etapas: demonstração visual no navegador e verificação de alojamento/publicação, incluindo Chat/Tarefas/Contas anteriores; depois anexos nas tarefas/entregas. Avaliação, manutenção, MAUI e offline mantêm planos próprios. Não marcar estas áreas nem a instalação online dos ficheiros como concluídas por esta entrega.
