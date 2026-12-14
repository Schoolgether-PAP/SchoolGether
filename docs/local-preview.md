# Pré-visualização local com a API publicada

Um servidor de ficheiros simples não permite necessariamente iniciar sessão:
a API publicada aceita apenas as origens configuradas no alojamento. Uma nova
porta local, por exemplo `http://127.0.0.1:57643`, não fica automaticamente autorizada.

Depois de gerar um pacote com `scripts/Publish-Web.ps1` e `-BasePath '/'`, executar:

```powershell
python -B scripts/preview_web.py --directory C:/PAP/artifacts/pacote/site --port 57643
```

Abrir `http://127.0.0.1:57643/app/?view=entrar`. Manter o processo em execução.
Não indicar a raiz do repositório, uma pasta privada ou um pacote de backend.

O servidor só escuta em `127.0.0.1`, rejeita outros cabeçalhos Host/origens e
encaminha apenas `/api/v1/` para `https://schoolgether-api.runasp.net`, com
validação TLS normal e sem seguir redirecionamentos. Não guarda nem regista
credenciais, tokens ou URLs dos pedidos. Os pedidos continuam sujeitos à
autenticação e às permissões da API real; alterações realizadas no painel
afetam os dados reais.

Apenas nas respostas locais, substitui a configuração da API pela própria
origem e arranca o Blazor em Development, que já admite HTTP local. Não altera
os ficheiros do pacote, o código de autenticação ou o CORS de produção.
Não disponibiliza WebSockets: a guarda de origem e o serviço de suporte em
tempo real permanecem sujeitos à configuração publicada e não foram validados
nesta correção. Não utilizar este servidor em produção.

Verificação do servidor, sem dependências adicionais:

```powershell
python -B -m unittest discover -s scripts -p test_preview_web.py
```
