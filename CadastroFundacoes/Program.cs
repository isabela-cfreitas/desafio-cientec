using System.Collections.Specialized;
using System.Net;
using System.Text;
using System.Web;

const string endereco = "http://localhost:8080/";

string caminhoBanco = Path.GetFullPath("fundacoes.db");
var banco = new BancoDeDados(caminhoBanco);
banco.Inicializar();

using var servidor = new HttpListener();
servidor.Prefixes.Add(endereco);
servidor.Start();

Console.WriteLine($"Banco de dados: {caminhoBanco}");
Console.WriteLine($"Acesse localmente em {endereco}");
Console.WriteLine("Pressione Ctrl+C no terminal para encerrar o servidor.");

while (true) {
    var pedido = servidor.GetContext();

    try {
        AtenderPedido(pedido.Request, pedido.Response);
    } catch (Exception erro) {
        Console.Error.WriteLine($"Erro em {pedido.Request.HttpMethod} {pedido.Request.Url?.AbsolutePath}:");
        Console.Error.WriteLine(erro);

        try {
            EnviarHtml(pedido.Response, 500, "<h1>Erro interno ao processar o pedido.</h1>");
        } catch (Exception erroResposta) {
            Console.Error.WriteLine($"Falha ao enviar a resposta de erro: {erroResposta.Message}");
        }
    } finally {
        pedido.Response.Close();
    }
}

void AtenderPedido(HttpListenerRequest requisicao, HttpListenerResponse resposta) {
    string? caminho = requisicao.Url?.AbsolutePath;

    switch ((requisicao.HttpMethod, caminho)) {
        case ("GET", "/"):
            EnviarHtml(resposta, 200, LerArquivo("cadastro.html"));
            break;

        case ("GET", "/estilo.css"):
            EnviarTexto(resposta, 200, "text/css", LerArquivo("estilo.css"));
            break;

        case ("GET", "/fundacoes/consulta"):
            ConsultarFundacao(requisicao, resposta);
            break;

        case ("POST", "/fundacoes"):
            SalvarFundacao(requisicao, resposta, editar: false);
            break;

        case ("POST", "/fundacoes/editar"):
            SalvarFundacao(requisicao, resposta, editar: true);
            break;

        case ("POST", "/fundacoes/excluir"):
            ExcluirFundacao(requisicao, resposta);
            break;

        default:
            EnviarMensagem(resposta, 404, "Página não encontrada.");
            break;
    }
}

void ConsultarFundacao(HttpListenerRequest requisicao, HttpListenerResponse resposta) {
    string cnpj = Fundacao.PadronizarCnpj(requisicao.QueryString["cnpj"]);
    var fundacao = banco.BuscarCnpj(cnpj);

    if (fundacao is null) {
        EnviarMensagem(resposta, 404, "Fundação não encontrada");
        return;
    }

    string html = string.Format(
        LerArquivo("edicao.html"),
        WebUtility.HtmlEncode(fundacao.Cnpj),
        WebUtility.HtmlEncode(fundacao.Nome),
        WebUtility.HtmlEncode(fundacao.Email),
        WebUtility.HtmlEncode(fundacao.Telefone),
        WebUtility.HtmlEncode(fundacao.Instituicao)
    );

    EnviarHtml(resposta, 200, html);
}

void SalvarFundacao(HttpListenerRequest requisicao, HttpListenerResponse resposta, bool editar) {
    var campos = LerFormulario(requisicao);

    var fundacao = new Fundacao {
        Nome = (campos["nome"] ?? "").Trim(),
        Cnpj = Fundacao.PadronizarCnpj(campos["cnpj"]),
        Email = (campos["email"] ?? "").Trim(),
        Telefone = (campos["telefone"] ?? "").Trim(),
        Instituicao = (campos["instituicao"] ?? "").Trim()
    };

    string? erroValidacao = fundacao.Validar();

    if (erroValidacao is not null) {
        EnviarMensagem(resposta, 422, erroValidacao);
        return;
    }

    const string mensagemDuplicidade = "Já existe uma fundação cadastrada com este CNPJ.";

    if (editar) {
        string cnpjOriginal = Fundacao.PadronizarCnpj(campos["cnpjOriginal"]);
        var resultado = banco.Alterar(cnpjOriginal, fundacao);

        switch (resultado) {
            case ResultadoAlteracao.Alterada:
                EnviarMensagem(resposta, 200, "Fundação alterada com sucesso!");
                break;

            case ResultadoAlteracao.NaoEncontrada:
                EnviarMensagem(resposta, 404, "Fundação não encontrada");
                break;

            case ResultadoAlteracao.CnpjDuplicado:
                EnviarMensagem(resposta, 409, mensagemDuplicidade);
                break;
        }

        return;
    }

    if (banco.Cadastrar(fundacao)) {
        EnviarMensagem(resposta, 201, "Fundação cadastrada com sucesso!");
    } else {
        EnviarMensagem(resposta, 409, mensagemDuplicidade);
    }
}

void ExcluirFundacao(HttpListenerRequest requisicao, HttpListenerResponse resposta) {
    var campos = LerFormulario(requisicao);
    string cnpj = Fundacao.PadronizarCnpj(campos["cnpjOriginal"]);

    if (banco.Excluir(cnpj)) {
        EnviarMensagem(resposta, 200, "Fundação excluída com sucesso!");
    } else {
        EnviarMensagem(resposta, 404, "Fundação não encontrada");
    }
}

static NameValueCollection LerFormulario(HttpListenerRequest requisicao) {
    using var leitor = new StreamReader(requisicao.InputStream, requisicao.ContentEncoding);
    return HttpUtility.ParseQueryString(leitor.ReadToEnd(), requisicao.ContentEncoding);
}

static string LerArquivo(string nomeArquivo) {
    string caminho = Path.Combine(AppContext.BaseDirectory, nomeArquivo);
    return File.ReadAllText(caminho);
}

static void EnviarMensagem(HttpListenerResponse resposta, int status, string mensagem) {
    string modelo = LerArquivo("mensagem.html");
    string html = string.Format(modelo, WebUtility.HtmlEncode(mensagem));
    EnviarHtml(resposta, status, html);
}

static void EnviarHtml(HttpListenerResponse resposta, int status, string html) {
    EnviarTexto(resposta, status, "text/html", html);
}

static void EnviarTexto(HttpListenerResponse resposta, int status, string tipo, string texto) {
    byte[] dados = Encoding.UTF8.GetBytes(texto);

    resposta.StatusCode = status;
    resposta.ContentType = $"{tipo}; charset=utf-8";
    resposta.ContentLength64 = dados.Length;
    resposta.OutputStream.Write(dados, 0, dados.Length);
}