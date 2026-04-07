using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.UI;

namespace RoboPaletizadorUnity
{
    public class UILoadController : MonoBehaviour
    {
        [Header("Dependências")]
        public ProjectPersistenceManager persistenceManager;
        
        [Header("Elementos de UI")]
        public Button btnCarregar;

        private void Start()
        {
            if (btnCarregar != null)
            {
                btnCarregar.onClick.AddListener(OnCarregarClicado);
            }
            else
            {
                Debug.LogError("[UI] O botão CARREGAR não foi referenciado no Inspector!");
            }
        }

        private void OnCarregarClicado()
        {
            // 1. Abre a janela do Windows e aguarda o usuário escolher o arquivo
            string caminhoDoArquivo = AbrirJanelaDoWindows();

            // 2. Verifica se o usuário escolheu algo ou se clicou em "Cancelar"
            if (!string.IsNullOrEmpty(caminhoDoArquivo))
            {
                Debug.Log($"[UI] Arquivo selecionado: {caminhoDoArquivo}");
                
                // 3. Manda para o Manager importar e aplicar na cena
                bool sucesso = persistenceManager.ImportarReceita(caminhoDoArquivo);
                
                if (sucesso)
                {
                    Debug.Log("[UI] Receita importada com sucesso. O PersistenceManager já deve trocar a cena.");
                }
                else
                {
                    Debug.LogError("[UI] Falha ao tentar importar a receita.");
                }
            }
            else
            {
                Debug.Log("[UI] O usuário cancelou a seleção de arquivo.");
            }
        }

        // ==============================================================================
        // MÁGICA NEGRA DO WINDOWS (P/Invoke) - Não precisa alterar nada daqui para baixo
        // ==============================================================================

        [DllImport("Comdlg32.dll", SetLastError = true, ThrowOnUnmappableChar = true, CharSet = CharSet.Auto)]
        private static extern bool GetOpenFileName([In, Out] OpenFileName ofn);

        private static string AbrirJanelaDoWindows()
        {
            OpenFileName ofn = new OpenFileName();
            ofn.structSize = Marshal.SizeOf(ofn);
            
            // Filtro para mostrar apenas arquivos .json
            ofn.filter = "Arquivos JSON (*.json)\0*.json\0Todos os Arquivos (*.*)\0*.*\0";
            
            ofn.file = new string(new char[256]);
            ofn.maxFile = ofn.file.Length;
            ofn.fileTitle = new string(new char[64]);
            ofn.maxFileTitle = ofn.fileTitle.Length;
            
            // Começa procurando na pasta padrão do seu projeto
            ofn.initialDir = Application.persistentDataPath;
            ofn.title = "Importar Projeto Cartesiano";
            ofn.defExt = "json";
            
            // Flags de segurança para não corromper o diretório ativo do Unity
            ofn.flags = 0x00080000 | 0x00001000 | 0x00000800 | 0x00000008; 

            if (GetOpenFileName(ofn))
            {
                return ofn.file;
            }
            return null;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private class OpenFileName
        {
            public int structSize = 0;
            public IntPtr dlgOwner = IntPtr.Zero;
            public IntPtr instance = IntPtr.Zero;
            public string filter = null;
            public string customFilter = null;
            public int maxCustFilter = 0;
            public int filterIndex = 0;
            public string file = null;
            public int maxFile = 0;
            public string fileTitle = null;
            public int maxFileTitle = 0;
            public string initialDir = null;
            public string title = null;
            public int flags = 0;
            public short fileOffset = 0;
            public short fileExtension = 0;
            public string defExt = null;
            public IntPtr custData = IntPtr.Zero;
            public IntPtr hook = IntPtr.Zero;
            public string templateName = null;
            public IntPtr reservedPtr = IntPtr.Zero;
            public int reservedInt = 0;
            public int flagsEx = 0;
        }
    }
}