using System;
using Unwind.Sim;
using UnityEngine.UIElements;

namespace Unwind.Presentation
{
    /// <summary>
    /// The input history of one fighter, newest run first. A new run reuses the row of the oldest and
    /// moves it to the top; an unchanged input only updates the tick count of the top row.
    /// </summary>
    public sealed class InputHistoryColumn
    {
        readonly VisualElement _container;
        readonly InputHistoryRow[] _rows;
        readonly InputIcons _icons;
        readonly Func<int, string> _tickText;
        readonly int _maxTicks;
        InputRun _top;
        int _newest = -1;

        /// <summary>Adds <paramref name="rows"/> hidden rows to <paramref name="container"/>.</summary>
        /// <param name="container">Element that holds the rows.</param>
        /// <param name="template">Row template.</param>
        /// <param name="icons">Direction and button sprites.</param>
        /// <param name="rows">Runs kept on screen.</param>
        /// <param name="maxTicks">Largest tick count of a run; a longer hold starts a new run.</param>
        /// <param name="tickText">Text of a tick count.</param>
        public InputHistoryColumn(VisualElement container, VisualTreeAsset template, InputIcons icons, int rows, int maxTicks,
            Func<int, string> tickText)
        {
            _container = container;
            _icons = icons;
            _maxTicks = maxTicks;
            _tickText = tickText;
            _rows = new InputHistoryRow[rows];
            for (var i = 0; i < rows; i++)
            {
                _rows[i] = new InputHistoryRow(template, icons);
                container.Add(_rows[i].Root);
            }
        }

        /// <summary>Shows or hides the column.</summary>
        public void SetVisible(bool visible) => _container.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        /// <summary>Forgets every run.</summary>
        public void Clear()
        {
            foreach (var row in _rows) row.Hide();
            _newest = -1;
        }

        /// <summary>Adds the sample of one tick.</summary>
        public void Record(in InputSample sample)
        {
            if (_rows.Length == 0) return;
            if (_newest >= 0 && _top.Ticks < _maxTicks && _top.Matches(sample))
            {
                _top.Ticks++;
                _rows[_newest].ShowTicks(_tickText(_top.Ticks));
                return;
            }

            _top = InputRun.Of(sample);
            _newest = (_newest + 1) % _rows.Length;
            var row = _rows[_newest];
            row.Root.SendToBack();
            row.Show(_top, _icons, _tickText(_top.Ticks));
        }
    }
}
