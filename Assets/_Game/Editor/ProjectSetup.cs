using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tcherex.SepeSouls.EditorTools
{
    /// <summary>Ajustes do projeto que o piloto espera (Git em texto, janela 1280×720, nome do jogo).</summary>
    public static class ProjectSetup
    {
        public static void Apply()
        {
            EditorSettings.serializationMode = SerializationMode.ForceText;
            VersionControlSettings.mode = "Visible Meta Files";
            PlayerSettings.companyName = "Tcherex";
            PlayerSettings.productName = "Brasa e Ruína";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
        }

        /// <summary>
        /// A luz 2D só funciona com o URP e o 2D Renderer. O template "Universal 2D" do Unity Hub já vem assim.
        /// </summary>
        public static bool CheckRenderPipeline()
        {
            var rp = GraphicsSettings.defaultRenderPipeline;
            if (rp == null)
            {
                const string msg = "Este projeto não está usando o URP. Crie o projeto pelo Unity Hub com o template " +
                                   "\"Universal 2D\" e copie a pasta do sepe-souls por cima, como diz o README.";
                if (Application.isBatchMode) Debug.LogError("[Tcherex] " + msg);
                else EditorUtility.DisplayDialog("Tcherex", msg, "Entendi");
                return false;
            }
            if (!rp.GetType().Name.Contains("Universal"))
                Debug.LogWarning("[Tcherex] O pipeline ativo não parece ser o URP: " + rp.GetType().Name);
            return true;
        }
    }
}
