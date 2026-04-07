using System;
using System.Collections.Generic;

namespace RoboPaletizadorUnity
{
    [Serializable]
    public class ProjectRecipeFile
    {
        public int schemaVersion = 1;
        public ProjectRecipeSettings settings = new ProjectRecipeSettings();
        public List<LastroRecipeData> lastros = new List<LastroRecipeData>();
    }

    [Serializable]
    public class ProjectRecipeSettings
    {
        public string projectName = "Projeto X";
        public float boxHeight = 300f;
        public float boxWidth = 320f;
        public float boxLength = 240f;
        public float xSpeed = 0f;
        public float ySpeed = 0f;
        public float xFactor = 4.17f;
        public float yFactor = 2.80f;
        public string creationType = "manual";
        public float displacementVertical = -65f;
        public float displacementHorizontal = -55f;
        public float incrementYForVerticalBox = -140f;
        public float incrementYForHorizontalBox = -140f;
        public float incrementXForVerticalBox = -250f;
        public float incrementXForHorizontalBox = 0f;
    }

    [Serializable]
    public class LastroRecipeData
    {
        public int idLayer;
        public List<BoxRecipeData> caixas = new List<BoxRecipeData>();
    }

    [Serializable]
    public class BoxRecipeData
    {
        public int id;
        public string orientacao = "horizontal";
        public double x;
        public double y;
        public double z;
        public double largura;
        public double altura;
        public double comprimento;
    }
}
