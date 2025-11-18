using MySql.Data.MySqlClient;
using System;

class Program
{
    private static readonly string conexaoString =
        "server=localhost; uid=root;pwd=root; database=hospital; port=3306";

    static void Main(string[] args)
    {
        string opcao = "";

        try
        {
            using (MySqlConnection conexao = new MySqlConnection(conexaoString))
            {
                conexao.Open();
                Console.WriteLine("Conexão com o banco de dados 'hospital' estabelecida com sucesso!");
                conexao.Close();
            }

            while (opcao.ToLower() != "q")
            {
                ExibirMenu();
                opcao = Console.ReadLine();
                Console.Clear();

                using (MySqlConnection conexao = new MySqlConnection(conexaoString))
                {
                    try
                    {
                        conexao.Open();
                        switch (opcao.ToLower())
                        {
                            case "1":
                                CadastrarPaciente(conexao);
                                break;
                            case "2":
                                ListarPacientesEmFila(conexao);
                                break;
                            case "3":
                                AtenderPaciente(conexao);
                                break;
                            case "4":
                                AlterarDadosPaciente(conexao);
                                break;
                            case "q":
                                Console.WriteLine("Saindo do sistema...");
                                break;
                            default:
                                Console.WriteLine("Opção inválida. Tente novamente.");
                                break;
                        }
                    }
                    catch (MySqlException ex)
                    {
                        Console.WriteLine($"\n[ERRO DE BANCO DE DADOS] Falha na operação: {ex.Message}");
                        Console.WriteLine("Dica: Verifique se o MySQL Server está rodando e se a senha está correta.");
                    }
                    conexao.Close();
                }

                if (opcao.ToLower() != "q")
                {
                    Console.WriteLine("\nPressione qualquer tecla para continuar...");
                    Console.ReadKey();
                    Console.Clear();
                }
            }
        }
        catch (MySqlException ex)
        {
            Console.WriteLine($"\n[ERRO CRÍTICO] Não foi possível conectar ao MySQL. Erro: {ex.Message}");
            Console.WriteLine("Verifique se o serviço do MySQL está iniciado e se a string de conexão está correta.");
        }
    }

    static void ExibirMenu()
    {
        Console.WriteLine("------------------------------------------");
        Console.WriteLine("          SISTEMA DE GESTÃO DE FILA       ");
        Console.WriteLine("------------------------------------------");
        Console.WriteLine("1. Cadastrar Paciente na Fila");
        Console.WriteLine("2. Listar Pacientes da Fila");
        Console.WriteLine("3. Atender Próximo Paciente");
        Console.WriteLine("4. Alterar Dados Cadastrais");
        Console.WriteLine("Q. Sair");
        Console.Write("\nEscolha uma opção: ");
    }

    static void CadastrarPaciente(MySqlConnection conexao)
    {
        Console.WriteLine("--- Cadastro de Paciente ---");

        Console.Write("Nome do Paciente: ");
        string nome = Console.ReadLine();

        int idade;
        Console.Write("Idade: ");
        while (!int.TryParse(Console.ReadLine(), out idade) || idade < 0)
        {
            Console.Write("Idade inválida. Digite um número inteiro: ");
        }

        Console.Write("Paciente Preferencial? (S/N): ");
        string prefInput = Console.ReadLine();
        bool preferencial = prefInput.Equals("S", StringComparison.OrdinalIgnoreCase);

        string sqlInsert = "INSERT INTO pacientes (Nome, Idade, Preferencial, DataCadastro) VALUES (@nome, @idade, @preferencial, @data)";

        using (MySqlCommand cmd = new MySqlCommand(sqlInsert, conexao))
        {
            cmd.Parameters.AddWithValue("@nome", nome);
            cmd.Parameters.AddWithValue("@idade", idade);
            cmd.Parameters.AddWithValue("@preferencial", preferencial);
            cmd.Parameters.AddWithValue("@data", DateTime.Now);

            int linhasAfetadas = cmd.ExecuteNonQuery();

            if (linhasAfetadas > 0)
            {
                Console.WriteLine($"\n Paciente '{nome}' cadastrado na fila como {(preferencial ? "PREFERENCIAL" : "COMUM")}.");
            }
            else
            {
                Console.WriteLine("\n Falha ao cadastrar o paciente.");
            }
        }
    }

    static void ListarPacientesEmFila(MySqlConnection conexao)
    {
        Console.WriteLine("--- Pacientes na Fila (Não Atendidos) ---");

        string sqlSelect = "SELECT Id, Nome, Idade, Preferencial, DataCadastro FROM pacientes WHERE Atendido = 0 ORDER BY Preferencial DESC, DataCadastro ASC";

        using (MySqlCommand cmd = new MySqlCommand(sqlSelect, conexao))
        using (MySqlDataReader reader = cmd.ExecuteReader())
        {
            if (!reader.HasRows)
            {
                Console.WriteLine("\n Não há pacientes na fila no momento.");
                return;
            }

            Console.WriteLine("--------------------------------------------------------------------------------");
            Console.WriteLine("| ID | Nome (Tipo)               | Idade | Entrada na Fila      ");
            Console.WriteLine("--------------------------------------------------------------------------------");

            while (reader.Read())
            {
                int id = Convert.ToInt32(reader["Id"]);
                string nome = reader.GetString("Nome");
                int idade = Convert.ToInt32(reader["Idade"]);
                bool preferencial = reader.GetBoolean("Preferencial");
                DateTime dataCadastro = reader.GetDateTime("DataCadastro");

                string tipo = preferencial ? "PREF." : "COMUM";
                string nomeFormatado = $"{nome} ({tipo})";

                Console.WriteLine($"| {id,-2} | {nomeFormatado,-25} | {idade,-5} | {dataCadastro:dd/MM HH:mm:ss}");
            }
            Console.WriteLine("--------------------------------------------------------------------------------");
        }
    }

    static void AtenderPaciente(MySqlConnection conexao)
    {
        string sqlSelectProximo = "SELECT Id, Nome FROM pacientes WHERE Atendido = 0 ORDER BY Preferencial DESC, DataCadastro ASC LIMIT 1";
        int idProximo = -1;
        string nomeProximo = "";

        using (MySqlCommand cmdSelect = new MySqlCommand(sqlSelectProximo, conexao))
        using (MySqlDataReader reader = cmdSelect.ExecuteReader())
        {
            if (reader.Read())
            {
                idProximo = Convert.ToInt32(reader["Id"]);
                nomeProximo = reader.GetString("Nome");
            }
        }

        if (idProximo == -1)
        {
            Console.WriteLine("\n Não há pacientes para atender.");
            return;
        }

        string sqlUpdateAtendimento = "UPDATE pacientes SET Atendido = 1 WHERE Id = @id";

        using (MySqlCommand cmdUpdate = new MySqlCommand(sqlUpdateAtendimento, conexao))
        {
            cmdUpdate.Parameters.AddWithValue("@id", idProximo);

            int linhasAfetadas = cmdUpdate.ExecuteNonQuery();

            if (linhasAfetadas > 0)
            {
                Console.WriteLine($"\n Paciente {nomeProximo} (ID: {idProximo}) foi ATENDIDO e removido da fila ativa.");
            }
            else
            {
                Console.WriteLine("\n Falha ao marcar o paciente como atendido.");
            }
        }
    }

    static void AlterarDadosPaciente(MySqlConnection conexao)
    {
        Console.WriteLine("--- Alteração de Dados Cadastrais ---");

        int idParaAtualizar;
        Console.Write("Digite o ID do paciente que deseja alterar: ");
        if (!int.TryParse(Console.ReadLine(), out idParaAtualizar))
        {
            Console.WriteLine("ID inválido.");
            return;
        }

        Console.Write("Novo Nome (ou Enter para manter): ");
        string novoNome = Console.ReadLine();

        int novaIdade = -1;
        Console.Write("Nova Idade (ou Enter para manter): ");
        string idadeInput = Console.ReadLine();
        if (!string.IsNullOrWhiteSpace(idadeInput))
        {
            while (!int.TryParse(idadeInput, out novaIdade) || novaIdade < 0)
            {
                Console.Write("Idade inválida. Digite um número inteiro: ");
                idadeInput = Console.ReadLine();
            }
        }

        Console.Write("Novo status Preferencial (S/N ou Enter para manter): ");
        string prefInput = Console.ReadLine();
        bool? novoPreferencial = null;

        if (prefInput.Equals("S", StringComparison.OrdinalIgnoreCase))
        {
            novoPreferencial = true;
        }
        else if (prefInput.Equals("N", StringComparison.OrdinalIgnoreCase))
        {
            novoPreferencial = false;
        }

        string sqlUpdate = "UPDATE pacientes SET ";
        bool primeiroCampo = true;

        if (!string.IsNullOrWhiteSpace(novoNome))
        {
            sqlUpdate += "Nome = @nome";
            primeiroCampo = false;
        }

        if (novaIdade != -1)
        {
            if (!primeiroCampo) sqlUpdate += ", ";
            sqlUpdate += "Idade = @idade";
            primeiroCampo = false;
        }

        if (novoPreferencial.HasValue)
        {
            if (!primeiroCampo) sqlUpdate += ", ";
            sqlUpdate += "Preferencial = @preferencial";
            primeiroCampo = false;
        }

        if (primeiroCampo)
        {
            Console.WriteLine("\nNenhum campo foi alterado.");
            return;
        }

        sqlUpdate += " WHERE Id = @id";

        using (MySqlCommand cmd = new MySqlCommand(sqlUpdate, conexao))
        {
            if (!string.IsNullOrWhiteSpace(novoNome)) cmd.Parameters.AddWithValue("@nome", novoNome);
            if (novaIdade != -1) cmd.Parameters.AddWithValue("@idade", novaIdade);
            if (novoPreferencial.HasValue) cmd.Parameters.AddWithValue("@preferencial", novoPreferencial.Value);

            cmd.Parameters.AddWithValue("@id", idParaAtualizar);

            int alterados = cmd.ExecuteNonQuery();

            if (alterados > 0)
            {
                Console.WriteLine($"\n Paciente ID {idParaAtualizar} atualizado com sucesso!");
            }
            else
            {
                Console.WriteLine("\n Nenhum registro encontrado ou alterado com este ID.");
            }
        }
    }
}