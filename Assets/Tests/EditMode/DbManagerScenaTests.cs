using System;
using NUnit.Framework;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public class DbManagerScenaTests
{
    [Test]
    public void ScenaZawieraDokladnieJedenDbManager()
    {
        Type typDbManager = Type.GetType(
            "DbManager, Assembly-CSharp");

        Assert.IsNotNull(typDbManager);

        string sciezka = "Assets/Scenes/Sky.unity";

        Scene scena = EditorSceneManager.GetSceneByPath(sciezka);

        bool otwartaPrzezTest = !scena.isLoaded;

        if (otwartaPrzezTest)
        {
            scena = EditorSceneManager.OpenScene(sciezka, OpenSceneMode.Additive);
        }

        try
        {
            int liczbaDbManager = 0;

            foreach (GameObject obiekt in scena.GetRootGameObjects())
            {
                liczbaDbManager += obiekt
                    .GetComponentsInChildren(typDbManager, true)
                    .Length;
            }

            Assert.AreEqual(1, liczbaDbManager, "Scena powinna zawieraæ dok³adnie jeden DbManager.");
        }
        finally
        {
            if (otwartaPrzezTest)
            {
                EditorSceneManager.CloseScene(scena, true);
            }
        }
    }
}