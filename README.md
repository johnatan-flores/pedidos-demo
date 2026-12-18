# Alecrim & Brasa · Cardápio online com pedidos e painel da cozinha

Sistema de pedidos para pizzaria e restaurante: o cliente monta o pedido no cardápio online, escolhe entrega ou retirada e acompanha o status em tempo real; a cozinha recebe tudo num painel com colunas, avança os pedidos e vê o faturamento do dia.

> A primeira visita pode levar até 1 minuto para abrir (o plano gratuito do Render "acorda" o serviço).

> **Projeto de demonstração da [JF Studio](https://johnatanflores.com.br/jf-studio/).** O restaurante, os pedidos e os clientes são fictícios e voltam ao padrão todo dia. Nada é cobrado.

**Demo:** https://pedidos-alecrim-brasa.onrender.com · **Painel:** https://pedidos-alecrim-brasa.onrender.com/painel · login `demo@jfstudio.com.br` / `demo1234`

## Veja funcionando

<table>
<tr>
<td width="34%" valign="top"><b>O cliente pede pelo celular</b><br><img src="docs/pedido-celular.gif" alt="Cliente escolhe uma Margherita grande e um refrigerante, informa o endereço e acompanha o pedido" width="100%"></td>
<td valign="top"><b>A cozinha recebe e avança o pedido</b><br><img src="docs/painel-cozinha.gif" alt="Painel da cozinha: um pedido novo chega, vai para o forno, sai para entrega e é concluído; depois um item é marcado como esgotado" width="100%"></td>
</tr>
</table>

Prefere em vídeo? [pedido no celular (MP4)](docs/pedido-celular.mp4) · [painel da cozinha (MP4)](docs/painel-cozinha.mp4)

## Telas

**Cardápio online**

<img src="docs/01-cardapio.webp" alt="Cardápio online no computador, com destaques e o carrinho ao lado" width="100%">

<table>
<tr>
<td align="center"><img src="docs/02-item-celular.webp" alt="Escolha de tamanho e observação do item" width="240"><br>Tamanho e observação</td>
<td align="center"><img src="docs/03-checkout-celular.webp" alt="Finalização com entrega, bairro, pagamento e dados" width="240"><br>Finalizar pedido</td>
<td align="center"><img src="docs/04-acompanhamento-celular.webp" alt="Acompanhamento do pedido em tempo real" width="240"><br>Acompanhamento ao vivo</td>
</tr>
</table>

**Painel da cozinha**

<img src="docs/05-painel-pedidos.webp" alt="Quadro de pedidos com colunas Novos, No forno, Prontos e em rota, Concluídos" width="100%">

<table>
<tr>
<td><img src="docs/06-painel-cardapio.webp" alt="Cardápio no painel: preços e itens esgotados" width="100%"><br>Preços e itens esgotados</td>
<td><img src="docs/07-painel-resumo.webp" alt="Resumo com faturamento de 7 dias e mais vendidos" width="100%"><br>Resumo do dia e da semana</td>
</tr>
</table>

## O que ele faz

**Para o cliente**
- Cardápio por categoria, com destaques e itens esgotados marcados
- Tamanhos (broto e grande), quantidade e observação por item ("sem cebola")
- Carrinho que sobrevive a um recarregar da página
- Entrega com taxa por bairro e tempo estimado, ou retirada no balcão
- Pix, cartão na entrega ou dinheiro com troco
- Página do pedido com o andamento ao vivo (recebido, no forno, saiu para entrega, entregue) e resumo para enviar no WhatsApp

**Para a cozinha (painel)**
- Quadro com colunas: novos, no forno, prontos e em rota, concluídos
- Pedido novo chega sozinho (atualiza a cada 8 s) e fica destacado
- Um botão avança cada pedido no fluxo certo (entrega ou retirada); cancelar pede confirmação
- Aviso de pedido atrasado pelo tempo estimado
- Cardápio: marcar item como esgotado e mudar preço, com efeito na hora
- Resumo: pedidos, faturamento, ticket médio, gráfico de 7 dias e mais vendidos
- Botão "Simular pedido" para ver a cozinha em ação

**Regras importantes no servidor**
- O navegador manda só os itens e quantidades: preços, taxa e total são calculados na API
- Item esgotado, bairro inválido, troco menor que o total e quantidades fora do limite são recusados
- O status só avança na ordem do fluxo

## Tecnologias

| Camada | Uso |
|---|---|
| Front-end | Angular 19 (standalone, signals, lazy loading) |
| API | .NET 8 Minimal API, EF Core, JWT, rate limiting |
| Banco | PostgreSQL (Neon) |
| Deploy | Docker multi-stage, um único serviço no Render |
| Qualidade | xUnit (preços, validações e fluxo de status) + GitHub Actions |

```
pedidos-demo/
├─ api/      API .NET (serve também o Angular compilado em wwwroot)
├─ web/      Front-end Angular
├─ tests/    Testes das regras de pedido
├─ Dockerfile
└─ render.yaml
```

## Rodando localmente

Pré-requisitos: .NET 8 SDK, Node 22 e um PostgreSQL (sem permissão para instalar, use um branch `dev` gratuito na Neon).

```powershell
$env:DATABASE_URL = "postgresql://usuario:senha@host/banco?sslmode=require"
$env:JWT_KEY      = [Convert]::ToBase64String((1..48 | % { Get-Random -Max 256 }))
$env:ADMIN_EMAIL  = "demo@jfstudio.com.br"
$env:ADMIN_SENHA  = "demo1234"

cd web; npm install; npx ng build; cd ..   # gera o site dentro de api/wwwroot
cd api; dotnet run --urls http://localhost:5090
```

Para mexer no front com recarga automática, em outro terminal: `cd web; npx ng serve` (abre em http://localhost:4200 e envia o `/api` para a porta 5090).

Testes: `dotnet test` na raiz.

## Deploy (Render + Neon)

1. Na Neon, crie um projeto novo e copie a connection string (sem as aspas).
2. No Render: **New → Blueprint**, apontando para este repositório.
3. Cole a connection string em `DATABASE_URL`. O `JWT_KEY` é gerado pelo Render.

## Segurança

- Nenhum segredo no código: tudo vem de variáveis de ambiente (`.env` está no `.gitignore`).
- Painel protegido por JWT; login e pedidos com limite de tentativas por IP.
- A página pública do pedido não mostra telefone nem endereço.
- Site marcado como `noindex`, por ser demonstração.

## Licença

Código para portfólio. Marca, textos e dados da Alecrim & Brasa são fictícios.
