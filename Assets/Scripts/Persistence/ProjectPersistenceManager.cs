using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace RoboPaletizadorUnity
{
    public class ProjectPersistenceManager : MonoBehaviour
    {
        [Header("Referencias")]
        public ProjectConfig config;
        public SimulationManager simulationManager;

        [Header("Persistencia")]
        public string pastaReceitas = "recipes";
        public string arquivoAutoSave = "autosave";
        public bool carregarAutoSaveAoIniciar = true;
        public bool autoSalvarAoFechar = true;

        private string _receitasPath;

        private void Awake()
        {
            _receitasPath = Path.Combine(Application.persistentDataPath, pastaReceitas);
            Directory.CreateDirectory(_receitasPath);

            if (simulationManager == null)
            {
                simulationManager = FindFirstObjectByType<SimulationManager>();
            }
        }

        private void Start()
        {
            if (!carregarAutoSaveAoIniciar)
            {
                return;
            }

            string pathAutoSave = ObterPathReceita(arquivoAutoSave);
            if (!File.Exists(pathAutoSave))
            {
                return;
            }

            bool temCenaComDados = config != null
                && config.temDadosSalvos
                && config.caixasSalvas != null
                && config.caixasSalvas.Count > 0;

            if (temCenaComDados)
            {
                return;
            }

            CarregarReceitaPorPath(pathAutoSave);
        }

        private void OnApplicationQuit()
        {
            if (!autoSalvarAoFechar)
            {
                return;
            }

            bool salvou = SalvarReceita(arquivoAutoSave);
            if (!salvou)
            {
                Debug.LogWarning("[Persistence] Falha no auto-save ao fechar o aplicativo.");
            }
        }

        public bool SalvarReceita(string nomeReceita)
        {
            if (config == null)
            {
                Debug.LogError("[Persistence] ProjectConfig nao atribuido.");
                return false;
            }

            if (simulationManager != null)
            {
                simulationManager.SalvarEstadoParaTransacaoDeCena();
            }

            ProjectRecipeFile receita = MontarReceitaDoEstadoAtual();
            string json = JsonConvert.SerializeObject(receita, Formatting.Indented);

            string arquivo = ObterPathReceita(nomeReceita);
            File.WriteAllText(arquivo, json);
            Debug.Log($"[Persistence] Receita salva em: {arquivo}");
            return true;
        }

        public bool CarregarReceita(string nomeReceita)
        {
            string arquivo = ObterPathReceita(nomeReceita);
            if (!File.Exists(arquivo))
            {
                Debug.LogWarning($"[Persistence] Receita nao encontrada: {arquivo}");
                return false;
            }

            return CarregarReceitaPorPath(arquivo);
        }

        public bool ExportarReceitaAtual(string pathCompleto)
        {
            if (string.IsNullOrWhiteSpace(pathCompleto))
            {
                Debug.LogWarning("[Persistence] Caminho de exportacao invalido.");
                return false;
            }

            if (simulationManager != null)
            {
                simulationManager.SalvarEstadoParaTransacaoDeCena();
            }

            ProjectRecipeFile receita = MontarReceitaDoEstadoAtual();
            string json = JsonConvert.SerializeObject(receita, Formatting.Indented);

            string pasta = Path.GetDirectoryName(pathCompleto);
            if (!string.IsNullOrWhiteSpace(pasta))
            {
                Directory.CreateDirectory(pasta);
            }

            File.WriteAllText(pathCompleto, json);
            Debug.Log($"[Persistence] Receita exportada para: {pathCompleto}");
            return true;
        }

        public bool ImportarReceita(string pathCompleto)
        {
            if (string.IsNullOrWhiteSpace(pathCompleto) || !File.Exists(pathCompleto))
            {
                Debug.LogWarning($"[Persistence] Arquivo para importacao nao encontrado: {pathCompleto}");
                return false;
            }

            return CarregarReceitaPorPath(pathCompleto);
        }

        public List<string> ListarReceitas()
        {
            if (!Directory.Exists(_receitasPath))
            {
                return new List<string>();
            }

            return Directory
                .GetFiles(_receitasPath, "*.json")
                .Select(Path.GetFileNameWithoutExtension)
                .OrderBy(nome => nome)
                .ToList();
        }

        public bool ExcluirReceita(string nomeReceita)
        {
            string arquivo = ObterPathReceita(nomeReceita);
            if (!File.Exists(arquivo))
            {
                return false;
            }

            File.Delete(arquivo);
            return true;
        }

        public string ObterPastaReceitas()
        {
            return _receitasPath;
        }

        private bool CarregarReceitaPorPath(string pathCompleto)
        {
            if (config == null)
            {
                Debug.LogError("[Persistence] ProjectConfig nao atribuido.");
                return false;
            }

            string json = File.ReadAllText(pathCompleto);
            if (string.IsNullOrWhiteSpace(json))
            {
                Debug.LogWarning("[Persistence] JSON vazio.");
                return false;
            }

            ProjectRecipeFile receita = TentarLerFormatoNovo(json);
            if (receita == null)
            {
                receita = TentarConverterFormatoLegado(json);
            }

            if (receita == null)
            {
                Debug.LogError("[Persistence] Nao foi possivel interpretar o JSON (nem formato novo nem legado).");
                return false;
            }

            AplicarReceitaNoConfig(receita);
            Debug.Log($"[Persistence] Receita carregada de: {pathCompleto}");

            if (simulationManager != null)
            {
                simulationManager.EntrarNaTelaPrincipal(restaurarEstadoSalvo: true);
            }
            else
            {
                config.retornarParaSimulacao = true;
            }

            return true;
        }

        private ProjectRecipeFile MontarReceitaDoEstadoAtual()
        {
            ProjectRecipeFile arquivo = new ProjectRecipeFile();
            arquivo.settings = new ProjectRecipeSettings
            {
                projectName = config.nomeDoProjeto,
                boxHeight = config.alturaDaCaixa,
                boxWidth = config.larguraDaCaixa,
                boxLength = config.comprimentoDaCaixa,
                xSpeed = config.velocidadeX,
                ySpeed = config.velocidadeY,
                xFactor = config.fatorX,
                yFactor = config.fatorY,
                displacementVertical = config.deslocamentoInicioVertical,
                displacementHorizontal = config.deslocamentoInicioHorizontal,
                incrementYForVerticalBox = config.incrementaYCaixaVertical,
                incrementYForHorizontalBox = config.incrementaYCaixaHorizontal,
                incrementXForVerticalBox = config.incrementaXCaixaVertical,
                incrementXForHorizontalBox = config.incrementaXCaixaHorizontal
            };

            Dictionary<int, LastroRecipeData> mapaLastros = new Dictionary<int, LastroRecipeData>();

            foreach (BoxData caixa in config.caixasSalvas)
            {
                if (!mapaLastros.TryGetValue(caixa.LastroIndex, out LastroRecipeData lastro))
                {
                    lastro = new LastroRecipeData { idLayer = caixa.LastroIndex };
                    mapaLastros.Add(caixa.LastroIndex, lastro);
                }

                lastro.caixas.Add(new BoxRecipeData
                {
                    id = caixa.Id,
                    orientacao = string.IsNullOrWhiteSpace(caixa.Orientacao) ? "horizontal" : caixa.Orientacao,
                    x = caixa.X,
                    y = caixa.Y,
                    z = caixa.Z,
                    largura = caixa.Largura,
                    altura = caixa.Altura,
                    comprimento = caixa.Comprimento
                });
            }

            arquivo.lastros = mapaLastros
                .OrderBy(item => item.Key)
                .Select(item => item.Value)
                .ToList();

            return arquivo;
        }

        private void AplicarReceitaNoConfig(ProjectRecipeFile receita)
        {
            if (receita.settings != null)
            {
                config.nomeDoProjeto = receita.settings.projectName;
                config.alturaDaCaixa = receita.settings.boxHeight;
                config.larguraDaCaixa = receita.settings.boxWidth;
                config.comprimentoDaCaixa = receita.settings.boxLength;
                config.velocidadeX = receita.settings.xSpeed;
                config.velocidadeY = receita.settings.ySpeed;
                config.fatorX = receita.settings.xFactor;
                config.fatorY = receita.settings.yFactor;
                config.deslocamentoInicioVertical = receita.settings.displacementVertical;
                config.deslocamentoInicioHorizontal = receita.settings.displacementHorizontal;
                config.incrementaYCaixaVertical = receita.settings.incrementYForVerticalBox;
                config.incrementaYCaixaHorizontal = receita.settings.incrementYForHorizontalBox;
                config.incrementaXCaixaVertical = receita.settings.incrementXForVerticalBox;
                config.incrementaXCaixaHorizontal = receita.settings.incrementXForHorizontalBox;
            }

            config.caixasSalvas.Clear();
            int lastroMaximo = 0;

            if (receita.lastros != null)
            {
                foreach (LastroRecipeData lastro in receita.lastros.OrderBy(l => l.idLayer))
                {
                    if (lastro == null || lastro.caixas == null)
                    {
                        continue;
                    }

                    lastroMaximo = Mathf.Max(lastroMaximo, lastro.idLayer);

                    foreach (BoxRecipeData caixa in lastro.caixas)
                    {
                        if (caixa == null)
                        {
                            continue;
                        }

                        config.caixasSalvas.Add(new BoxData
                        {
                            Id = caixa.id,
                            LastroIndex = lastro.idLayer,
                            X = caixa.x,
                            Y = caixa.y,
                            Z = caixa.z,
                            Largura = caixa.largura <= 0 ? config.larguraDaCaixa : caixa.largura,
                            Altura = caixa.altura <= 0 ? config.alturaDaCaixa : caixa.altura,
                            Comprimento = caixa.comprimento <= 0 ? config.comprimentoDaCaixa : caixa.comprimento,
                            Orientacao = string.IsNullOrWhiteSpace(caixa.orientacao) ? "horizontal" : caixa.orientacao
                        });
                    }
                }
            }

            config.lastroAtualSalvo = receita.lastros != null && receita.lastros.Count > 0 ? lastroMaximo : 0;
            config.temDadosSalvos = config.caixasSalvas.Count > 0;
            config.retornarParaSimulacao = true;
            config.simulacaoIniciada = true;
        }

        private ProjectRecipeFile TentarLerFormatoNovo(string json)
        {
            try
            {
                ProjectRecipeFile receita = JsonConvert.DeserializeObject<ProjectRecipeFile>(json);
                if (receita == null)
                {
                    return null;
                }

                if (receita.settings == null)
                {
                    receita.settings = new ProjectRecipeSettings();
                }

                if (receita.lastros == null)
                {
                    receita.lastros = new List<LastroRecipeData>();
                }

                return receita;
            }
            catch
            {
                return null;
            }
        }

        private ProjectRecipeFile TentarConverterFormatoLegado(string json)
        {
            try
            {
                JObject raiz = JObject.Parse(json);

                if (raiz["settings"] == null)
                {
                    return null;
                }

                ProjectRecipeFile arquivo = new ProjectRecipeFile();
                arquivo.settings = LerSettingsLegado((JObject)raiz["settings"]);

                List<LastroRecipeData> lastros = new List<LastroRecipeData>();

                foreach (JProperty propriedade in raiz.Properties())
                {
                    if (!propriedade.Name.StartsWith("lastro", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (!(propriedade.Value is JObject lastroObj))
                    {
                        continue;
                    }

                    int indiceLastro = ExtrairIndiceNumerico(propriedade.Name, prefixo: "lastro");
                    if (indiceLastro < 1)
                    {
                        indiceLastro = 1;
                    }

                    LastroRecipeData lastro = new LastroRecipeData
                    {
                        idLayer = indiceLastro - 1,
                        caixas = new List<BoxRecipeData>()
                    };

                    foreach (JProperty propCaixa in lastroObj.Properties())
                    {
                        if (!(propCaixa.Value is JObject caixaObj))
                        {
                            continue;
                        }

                        int idCaixa = ExtrairIndiceNumerico(propCaixa.Name, prefixo: "caixa");
                        if (idCaixa <= 0)
                        {
                            idCaixa = lastro.caixas.Count + 1;
                        }

                        string orientacao = caixaObj.Value<string>("orientacao") ?? "horizontal";

                        lastro.caixas.Add(new BoxRecipeData
                        {
                            id = idCaixa,
                            orientacao = orientacao,
                            x = LerDoubleLegado(caixaObj["x"], 0d),
                            y = LerDoubleLegado(caixaObj["y"], 0d),
                            z = 0d,
                            largura = LerDoubleLegado(caixaObj["largura"], arquivo.settings.boxWidth),
                            altura = LerDoubleLegado(caixaObj["altura"], arquivo.settings.boxHeight),
                            comprimento = LerDoubleLegado(caixaObj["comprimento"], arquivo.settings.boxLength)
                        });
                    }

                    lastros.Add(lastro);
                }

                arquivo.lastros = lastros.OrderBy(l => l.idLayer).ToList();
                return arquivo;
            }
            catch
            {
                return null;
            }
        }

        private static ProjectRecipeSettings LerSettingsLegado(JObject settings)
        {
            return new ProjectRecipeSettings
            {
                projectName = settings.Value<string>("projectName") ?? "Projeto Importado",
                boxHeight = (float)LerDoubleLegado(settings["boxHeight"], 300d),
                boxWidth = (float)LerDoubleLegado(settings["boxWidth"], 320d),
                boxLength = (float)LerDoubleLegado(settings["boxLength"], 240d),
                xSpeed = (float)LerDoubleLegado(settings["xSpeed"], 0d),
                ySpeed = (float)LerDoubleLegado(settings["ySpeed"], 0d),
                xFactor = (float)LerDoubleLegado(settings["xFactor"], 4.17d),
                yFactor = (float)LerDoubleLegado(settings["yFactor"], 2.80d),
                creationType = settings.Value<string>("creationType") ?? "manual",
                displacementVertical = (float)LerDoubleLegado(settings["displacementVertical"], -65d),
                displacementHorizontal = (float)LerDoubleLegado(settings["displacementHorizontal"], -55d),
                incrementYForVerticalBox = (float)LerDoubleLegado(settings["incrementYForVerticalBox"], -140d),
                incrementYForHorizontalBox = (float)LerDoubleLegado(settings["incrementYForHorizontalBox"], -140d),
                incrementXForVerticalBox = (float)LerDoubleLegado(settings["incrementXForVerticalBox"], -250d),
                incrementXForHorizontalBox = (float)LerDoubleLegado(settings["incrementXForHorizontalBox"], 0d)
            };
        }

        private static int ExtrairIndiceNumerico(string texto, string prefixo)
        {
            if (string.IsNullOrWhiteSpace(texto))
            {
                return -1;
            }

            string apenasNumero = texto.Substring(prefixo.Length);
            return int.TryParse(apenasNumero, NumberStyles.Integer, CultureInfo.InvariantCulture, out int indice)
                ? indice
                : -1;
        }

        private static double LerDoubleLegado(JToken token, double fallback)
        {
            if (token == null)
            {
                return fallback;
            }

            if (token.Type == JTokenType.Float || token.Type == JTokenType.Integer)
            {
                return token.Value<double>();
            }

            string texto = token.Value<string>();
            if (string.IsNullOrWhiteSpace(texto))
            {
                return fallback;
            }

            if (double.TryParse(texto, NumberStyles.Any, CultureInfo.InvariantCulture, out double valorInvariavel))
            {
                return valorInvariavel;
            }

            if (double.TryParse(texto, NumberStyles.Any, CultureInfo.CurrentCulture, out double valorLocal))
            {
                return valorLocal;
            }

            return fallback;
        }

        private string ObterPathReceita(string nomeReceita)
        {
            string nomeSeguro = SanitizarNomeArquivo(nomeReceita);
            return Path.Combine(_receitasPath, nomeSeguro + ".json");
        }

        private static string SanitizarNomeArquivo(string nome)
        {
            string baseNome = string.IsNullOrWhiteSpace(nome) ? "receita" : nome.Trim();
            foreach (char c in Path.GetInvalidFileNameChars())
            {
                baseNome = baseNome.Replace(c, '_');
            }

            return baseNome;
        }
    }
}
