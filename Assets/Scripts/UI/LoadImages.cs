using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;


public class LoadImages : MonoBehaviour
{
    [System.Serializable]
    public struct CardImage
    {
        public string fileName; // e.g., "milestone_1.png"
        public Image targetImage; // Drag the card's Image GameObject here
    }

    public CardImage[] milestoneCards;

    void Start()
    {
        foreach (var card in milestoneCards)
        {
            string filePath = Path.Combine(Application.streamingAssetsPath, "images", card.fileName);

            if (File.Exists(filePath) && card.targetImage != null)
            {
                byte[] imageBytes = File.ReadAllBytes(filePath);
                Texture2D texture = new Texture2D(2, 2);

                if (texture.LoadImage(imageBytes))
                {
                    Sprite sprite = Sprite.Create(
                        texture,
                        new Rect(0, 0, texture.width, texture.height),
                        new Vector2(0.5f, 0.5f)
                    );
                    card.targetImage.sprite = sprite;
                }
            }
            else
            {
                Debug.LogWarning("Image not found at: " + filePath);
            }
        }
    }
}


