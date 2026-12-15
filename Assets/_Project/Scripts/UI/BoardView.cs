using System;
using System.Collections.Generic;
using Bingo.App.Views;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bingo.UI
{
    /// <summary>The 5x5 card on screen. Builds the cells, forwards taps and plays cell animations.</summary>
    public sealed class BoardView : MonoBehaviour, IBoardView
    {
        [SerializeField] BallPalette palette;
        [SerializeField] CellView cellPrefab;
        [SerializeField] RectTransform cellRoot;
        [SerializeField] RectTransform headerPrefab;
        [SerializeField] RectTransform headerRoot;

        readonly List<CellView> _cells = new List<CellView>();
        readonly List<GameObject> _headers = new List<GameObject>();

        public event Action<int> CellClicked;

        public void Build(int rows, int columns, string columnLetters)
        {
            bool sameShape = _cells.Count == rows * columns && _headers.Count == columns;

            if (!sameShape)
            {
                Clear(_cells, c => c.gameObject);
                Clear(_headers, h => h);

                foreach (var grid in new[] { cellRoot.GetComponent<GridLayoutGroup>(), headerRoot.GetComponent<GridLayoutGroup>() })
                {
                    grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                    grid.constraintCount = columns;
                }

                for (int c = 0; c < columns; c++)
                {
                    var header = Instantiate(headerPrefab, headerRoot);
                    var image = header.GetComponent<Image>();
                    var label = header.GetComponentInChildren<TMP_Text>();
                    var tile = palette.HeaderSprite(c);

                    if (tile != null)
                    {
                        // Ready-made tile with its letter baked in.
                        image.sprite = tile;
                        image.type = Image.Type.Simple;
                        image.preserveAspect = true;
                        image.color = Color.white;
                        label.gameObject.SetActive(!palette.headerTilesHaveLetters);
                        if (!palette.headerTilesHaveLetters) label.text = columnLetters[c].ToString();
                    }
                    else
                    {
                        image.color = palette.ForColumn(c);
                        label.text = columnLetters[c].ToString();
                    }
                    _headers.Add(header.gameObject);
                }

                for (int i = 0; i < rows * columns; i++)
                {
                    var cell = Instantiate(cellPrefab, cellRoot);
                    cell.name = $"Cell_{i}";
                    cell.Init(i, index => CellClicked?.Invoke(index));
                    _cells.Add(cell);
                }
            }
        }

        public RectTransform CellRect(int index) => index >= 0 && index < _cells.Count ? (RectTransform)_cells[index].transform : null;

        public void SetNumber(int index, string text) => _cells[index].SetNumber(text);

        public void SetState(int index, CellVisualState state) => _cells[index].SetState(state);

        public void PlayWrongFeedback(int index) => _cells[index].PlayWrong();

        public void HighlightCells(IReadOnlyList<int> indices)
        {
            foreach (int i in indices) _cells[i].PlayHighlight();
        }

        public void ShowHint(IReadOnlyList<int> indices, float seconds)
        {
            foreach (int i in indices) _cells[i].ShowHint(seconds);
        }

        public void PlayShieldFeedback(int index) => _cells[index].PlayShield();

        public void SetNearWinCells(IReadOnlyList<int> indices)
        {
            for (int i = 0; i < _cells.Count; i++)
            {
                bool near = false;
                if (indices != null)
                    for (int k = 0; k < indices.Count; k++)
                        if (indices[k] == i) { near = true; break; }
                _cells[i].SetNearWin(near);
            }
        }

        public void SetInteractable(bool interactable)
        {
            foreach (var cell in _cells) cell.SetInteractable(interactable);
        }

        static void Clear<T>(List<T> list, Func<T, GameObject> toObject)
        {
            foreach (var item in list) if (item != null) Destroy(toObject(item));
            list.Clear();
        }
    }
}
