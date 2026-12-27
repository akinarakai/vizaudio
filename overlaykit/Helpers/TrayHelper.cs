namespace overlaykit.Helpers
{
    public static class TrayHelper
    {
        public static ToolStripMenuItem CreateToggle(
            string title,
            bool initialState,
            Action<bool> onToggled)
        {
            var item = new ToolStripMenuItem(title) { Checked = initialState };
            item.Click += (s, e) =>
            {
                item.Checked = !item.Checked;
                onToggled(item.Checked);
            };
            return item;
        }

        public static ToolStripMenuItem CreateEnumMenu<TEnum>(
            string title,
            TEnum currentValue,
            Action<TEnum> onChanged,
            int width = 150) where TEnum : struct, Enum
        {
            var menuItem = new ToolStripMenuItem(title);
            var combo = CreateComboBox(width);

            foreach (var value in Enum.GetValues<TEnum>())
                combo.Items.Add(value);

            combo.SelectedItem = currentValue;
            combo.SelectedIndexChanged += (s, e) =>
            {
                if (combo.SelectedItem is TEnum selected)
                    onChanged(selected);
            };

            menuItem.DropDownItems.Add(combo);
            return menuItem;
        }

        public static ToolStripMenuItem CreatePercentMenu(
            string title,
            int minPercent,
            int maxPercent,
            int stepPercent,
            float currentValue,
            Action<float> onChanged,
            int width = 100)
        {
            var menuItem = new ToolStripMenuItem(title);
            var combo = CreateComboBox(width);

            for (int p = minPercent; p <= maxPercent; p += stepPercent)
                combo.Items.Add($"{p}%");

            int currentPercent = (int)MathF.Round(currentValue * 100f);
            int snapped = Math.Clamp(
                (int)MathF.Round((float)currentPercent / stepPercent) * stepPercent,
                minPercent,
                maxPercent
            );

            combo.SelectedItem = $"{snapped}%";
            combo.SelectedIndexChanged += (s, e) =>
            {
                if (combo.SelectedItem is string text &&
                    int.TryParse(text.TrimEnd('%'), out int percent))
                {
                    onChanged(percent / 100f);
                }
            };

            menuItem.DropDownItems.Add(combo);
            return menuItem;
        }

        public static ToolStripMenuItem CreateEnumCheckListMenu<TEnum>(
            string title,
            ICollection<TEnum> selectedItems,
            Action<List<TEnum>> onChanged) where TEnum : struct, Enum
        {
            var root = new ToolStripMenuItem(title);

            root.DropDown.Closing += (s, e) =>
            {
                if (e.CloseReason == ToolStripDropDownCloseReason.ItemClicked)
                    e.Cancel = true;
            };

            foreach (var value in Enum.GetValues<TEnum>())
            {
                if (value.ToString() == "None")
                    continue;

                var item = new ToolStripMenuItem(value.ToString())
                {
                    Checked = selectedItems.Contains(value),
                    CheckOnClick = true
                };

                item.CheckedChanged += (s, e) =>
                {
                    if (item.Checked)
                    {
                        if (!selectedItems.Contains(value))
                            selectedItems.Add(value);
                    }
                    else
                    {
                        selectedItems.Remove(value);
                    }

                    onChanged(selectedItems.ToList());
                };

                root.DropDownItems.Add(item);
            }

            return root;
        }

        public static ToolStripMenuItem CreateAction(string title, Action onClick)
        {
            var item = new ToolStripMenuItem(title);
            item.Click += (s, e) => onClick();
            return item;
        }

        public static ToolStripComboBox CreateComboBox(int width = 150) => new()
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            AutoSize = false,
            Width = width
        };

        public static ContextMenuStrip BuildMenu(params ToolStripItem?[] items)
        {
            var menu = new ContextMenuStrip();
            foreach (var item in items)
            {
                if (item != null)
                    menu.Items.Add(item);
            }
            return menu;
        }
    }
}