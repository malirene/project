using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MenuPlanner
{
    public class MainForm : Form
    {
        private readonly IDishRepository _dishRepo;
        private readonly IMenuRepository _menuRepo;
        private readonly bool _silentMode;

        private readonly MenuPlannerService _plannerService;
        private DailyMenu? _currentMenu;


        //элементы первой вкладки
        private NumericUpDown numMaxCalories = null!;
        private ComboBox cmbDietFilter = null!;
        private CheckedListBox clbAllergens = null!;
        private ComboBox cmbStrategy = null!;
        private DateTimePicker dtpMenuDate = null!;
        private DataGridView dgvGeneratedMenu = null!;
        private DataGridView dgvShoppingList = null!;
        private Label lblMenuSummary = null!;
        private ListBox lstRejected = null!;

        //элементы второй вкладки (каталог блюд)
        private DataGridView dgvCatalog = null!;

        //элементы третьей вкладки (добавление блюд)
        private TextBox txtDishName = null!;
        private ComboBox cmbDishType = null!;
        private ComboBox cmbMealType = null!;
        private ComboBox cmbDishDiet = null!;
        private TextBox txtIngName = null!;
        private NumericUpDown numKcal = null!;
        private NumericUpDown numProt = null!;
        private NumericUpDown numFats = null!;
        private NumericUpDown numCarbs = null!;
        private NumericUpDown numWeight = null!;
        private ComboBox cmbIngAllergen = null!;
        private ListBox lstAddedIngredients = null!;
        private readonly List<DishIngredient> _draftIngredients = new();

        // элементы четвертой вкладки (история меню)
        private DataGridView dgvSavedMenus = null!;

        public MainForm(IDishRepository dishRepo, IMenuRepository menuRepo, bool silentMode = false)
        {
            _dishRepo = dishRepo;
            _menuRepo = menuRepo;
            _silentMode = silentMode;

            _plannerService = new MenuPlannerService(_dishRepo, new WeightLossSelectionStrategy());
            _currentMenu = _menuRepo.GetAll().FirstOrDefault();

            InitializeWindow();
            RefreshCatalogGrid();
            RefreshHistoryGrid();
            if (_currentMenu != null)
            {
                DisplayMenuAndShoppingList(_currentMenu);
            }
        }

        private void InitializeWindow()
        {
            Text = "Планировщик меню";
            Size = new Size(1400, 720);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f);

            var tabs = new TabControl { Dock = DockStyle.Fill };
            tabs.TabPages.Add(BuildPlannerTab());
            tabs.TabPages.Add(BuildCatalogTab());
            tabs.TabPages.Add(BuildAddDishTab());
            tabs.TabPages.Add(BuildHistoryTab());

            Controls.Add(tabs);
        }

        //первая вкладка (подбор меню)
        private TabPage BuildPlannerTab()
        {
            var page = new TabPage("Подбор меню и список покупок");

            var leftPanel = new Panel { Dock = DockStyle.Left, Width = 320, Padding = new Padding(12) };

            int y = 10;
            leftPanel.Controls.Add(new Label { Text = "Дата меню:", Location = new Point(12, y), AutoSize = true });
            dtpMenuDate = new DateTimePicker { Location = new Point(12, y + 22), Width = 280, Format = DateTimePickerFormat.Short };
            leftPanel.Controls.Add(dtpMenuDate);

            y += 60;
            leftPanel.Controls.Add(new Label { Text = "Макс. калорийность:", Location = new Point(12, y), AutoSize = true });
            numMaxCalories = new NumericUpDown
            {
                Location = new Point(12, y + 22),
                Width = 280,
                Minimum = 500,
                Maximum = 6000,
                Increment = 50,
                Value = (decimal)PlannerConfiguration.GetInstance().DefaultDailyCalories
            };
            leftPanel.Controls.Add(numMaxCalories);

            y += 60;
            leftPanel.Controls.Add(new Label { Text = "Как подбирать питание:", Location = new Point(12, y), AutoSize = true });
            cmbStrategy = new ComboBox { Location = new Point(12, y + 22), Width = 280, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbStrategy.Items.Add(new StrategyItem(new WeightLossSelectionStrategy()));
            cmbStrategy.Items.Add(new StrategyItem(new MuscleGainSelectionStrategy()));
            cmbStrategy.SelectedIndex = 0;
            leftPanel.Controls.Add(cmbStrategy);

            y += 60;
            leftPanel.Controls.Add(new Label { Text = "Требуемая диета:", Location = new Point(12, y), AutoSize = true });
            cmbDietFilter = new ComboBox { Location = new Point(12, y + 22), Width = 280, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbDietFilter.Items.Add("Любая");
            foreach (DietaryTag tag in Enum.GetValues(typeof(DietaryTag)))
            {
                if (tag != DietaryTag.None) cmbDietFilter.Items.Add(tag);
            }
            cmbDietFilter.SelectedIndex = 0;
            leftPanel.Controls.Add(cmbDietFilter);

            y += 60;
            leftPanel.Controls.Add(new Label { Text = "Исключить аллергены:", Location = new Point(12, y), AutoSize = true });
            clbAllergens = new CheckedListBox { Location = new Point(12, y + 22), Width = 280, Height = 120, CheckOnClick = true };
            clbAllergens.Items.AddRange(new object[] { "Лактоза", "Глютен", "Орехи", "Рыба", "Яйца" });
            leftPanel.Controls.Add(clbAllergens);

            y += 155;
            var btnGenerate = new Button
            {
                Text = "Подобрать меню и сохранить",
                Location = new Point(12, y),
                Width = 280,
                Height = 40,
                BackColor = Color.FromArgb(0, 120, 215),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnGenerate.Click += BtnGenerate_Click;
            leftPanel.Controls.Add(btnGenerate);

            y += 50;
            leftPanel.Controls.Add(new Label { Text = "Отклонённые блюда:", Location = new Point(12, y), AutoSize = true });
            lstRejected = new ListBox { Location = new Point(12, y + 22), Width = 280, Height = 140 };
            leftPanel.Controls.Add(lstRejected);

            //таблицы меню и покупок
            var rightPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12) };

            var lblMenuTitle = new Label { Text = "Подобранное меню на день:", Dock = DockStyle.Top, Height = 24, Font = new Font("Segoe UI", 10f, FontStyle.Bold) };
            dgvGeneratedMenu = CreateStyledGrid();
            dgvGeneratedMenu.Dock = DockStyle.Top;
            dgvGeneratedMenu.Height = 200;

            lblMenuSummary = new Label
            {
                Text = "Итого: 0 ккал | Б: 0г | Ж: 0г | У: 0г",
                Dock = DockStyle.Top,
                Height = 28,
                ForeColor = Color.DarkGreen,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };

            var lblShopTitle = new Label { Text = "Список покупок:", Dock = DockStyle.Top, Height = 26, Font = new Font("Segoe UI", 10f, FontStyle.Bold) };
            dgvShoppingList = CreateStyledGrid();
            dgvShoppingList.Dock = DockStyle.Fill;

            rightPanel.Controls.Add(dgvShoppingList);
            rightPanel.Controls.Add(lblShopTitle);
            rightPanel.Controls.Add(lblMenuSummary);
            rightPanel.Controls.Add(dgvGeneratedMenu);
            rightPanel.Controls.Add(lblMenuTitle);

            page.Controls.Add(rightPanel);
            page.Controls.Add(leftPanel);
            return page;
        }

        private void BtnGenerate_Click(object? sender, EventArgs e)
        {
            var constraints = new UserDietaryConstraints
            {
                MaxDailyCalories = (double)numMaxCalories.Value,
                RequiredTag = cmbDietFilter.SelectedItem is DietaryTag tag ? tag : null,
                ExcludedAllergens = clbAllergens.CheckedItems.Cast<string>().ToList()
            };

            if (cmbStrategy.SelectedItem is StrategyItem stratItem)
            {
                _plannerService.SetStrategy(stratItem.Strategy);
            }

            var menu = _plannerService.CreateMenuForDay(dtpMenuDate.Value.Date, constraints, out var rejected);

            lstRejected.Items.Clear();
            foreach (var msg in rejected) lstRejected.Items.Add(msg);

            if (menu.Dishes.Count == 0)
            {
                if (!_silentMode)
                {
                    MessageBox.Show("Подходящих блюд под заданные ограничения не найдено", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return;
            }

            try
            {
                _menuRepo.Save(menu);
                _currentMenu = menu;
                DisplayMenuAndShoppingList(menu);
                RefreshHistoryGrid();

                if (!_silentMode)
                {
                    MessageBox.Show("Меню сохранено", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                if (!_silentMode)
                {
                    MessageBox.Show($"Ошибка при сохранении меню в базу данных: {ex.Message}", "Ошибка БД", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }

        }

        private void DisplayMenuAndShoppingList(DailyMenu menu)
        {
            dgvGeneratedMenu.DataSource = menu.Dishes.Select(d => new
            {
                Прием = d.RecommendedMealType.ToString(),
                Блюдо = d.Name,
                Тип = d.GetType().Name,
                Ккал = Math.Round(d.GetTotalCalories(), 1),
                Белки = Math.Round(d.GetTotalProteins(), 1),
                Жиры = Math.Round(d.GetTotalFats(), 1),
                Углеводы = Math.Round(d.GetTotalCarbs(), 1)
            }).ToList();

            if (dgvGeneratedMenu.Columns["Блюдо"] != null)
            {
                dgvGeneratedMenu.Columns["Блюдо"].FillWeight = 200;
            }


            lblMenuSummary.Text = $"Итого за день: {menu.GetTotalCalories():F1} ккал | Б: {menu.GetTotalProteins():F1} г | Ж: {menu.GetTotalFats():F1} г | У: {menu.GetTotalCarbs():F1} г";

            var shoppingList = _plannerService.GenerateShoppingList(menu);
            var iterator = shoppingList.GetIterator();
            var rows = new List<object>();
            int idx = 1;
            while (iterator.HasNext())
            {
                var item = iterator.Next();
                rows.Add(new
                {
                    Номер = idx++,
                    Продукт = item.IngredientName,
                    Вес_грамм = Math.Round(item.TotalWeightGrams, 0),
                    Используется_в_блюдах = string.Join(", ", item.UsedInDishes)
                });
            }
            dgvShoppingList.DataSource = rows;
        }

        //вторая вкладка(каталог блюд)
        private TabPage BuildCatalogTab()
        {
            var page = new TabPage("Каталог блюд");
            var topBar = new Panel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(10) };

            var btnRefresh = new Button { Text = "Обновить список", Location = new Point(10, 10), Width = 150, Height = 30 };
            btnRefresh.Click += (_, _) => RefreshCatalogGrid();

            var btnDelete = new Button
            {
                Text = "Удалить выбранное блюдо",
                Location = new Point(175, 10),
                Width = 200,
                Height = 30,
                BackColor = Color.IndianRed,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnDelete.Click += BtnDeleteDish_Click;

            topBar.Controls.Add(btnRefresh);
            topBar.Controls.Add(btnDelete);

            dgvCatalog = CreateStyledGrid();
            dgvCatalog.Dock = DockStyle.Fill;

            page.Controls.Add(dgvCatalog);
            page.Controls.Add(topBar);
            return page;
        }

        private void RefreshCatalogGrid()
        {
            var dishes = _dishRepo.GetAll();
            dgvCatalog.DataSource = dishes.Select(d =>
            {
                var allergens = d.Ingredients
                    .Where(i => !string.IsNullOrEmpty(i.Ingredient.AllergenTag))
                    .Select(i => i.Ingredient.AllergenTag!)
                    .Distinct();

                return new
                {
                    ID = d.Id,
                    Название = d.Name,
                    Категория = d.GetType().Name,
                    Прием = d.RecommendedMealType.ToString(),
                    Диета = d.Tag.ToString(),
                    Ккал = Math.Round(d.GetTotalCalories(), 1),
                    Белки = Math.Round(d.GetTotalProteins(), 1),
                    Аллергены = allergens.Any() ? string.Join(", ", allergens) : "нет",
                };
            }).ToList();

            if (dgvCatalog.Columns["ID"] != null)
                dgvCatalog.Columns["ID"].FillWeight = 40;

            if (dgvCatalog.Columns["Название"] != null)
                dgvCatalog.Columns["Название"].FillWeight = 220;
        }


        private void BtnDeleteDish_Click(object? sender, EventArgs e)
        {
            if (dgvCatalog.CurrentRow == null) return;
            int id = (int)dgvCatalog.CurrentRow.Cells["ID"].Value;

            if (MessageBox.Show($"Удалить блюдо из базы данных?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                _dishRepo.Delete(id);
                RefreshCatalogGrid();
            }
        }

        //третья вкладка (добавление блюда)
        private TabPage BuildAddDishTab()
        {
            var page = new TabPage("Добавить блюдо");
            var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(15) };

            int y = 15;
            panel.Controls.Add(new Label { Text = "Название блюда:", Location = new Point(15, y), AutoSize = true });
            txtDishName = new TextBox { Location = new Point(180, y - 3), Width = 260 };
            panel.Controls.Add(txtDishName);

            y += 38;
            panel.Controls.Add(new Label { Text = "Тип:", Location = new Point(15, y), AutoSize = true });
            cmbDishType = new ComboBox { Location = new Point(180, y - 3), Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbDishType.Items.AddRange(new object[] { "Горячее блюдо", "Салат", "Напиток" });
            cmbDishType.SelectedIndex = 0;
            panel.Controls.Add(cmbDishType);

            y += 38;
            panel.Controls.Add(new Label { Text = "Прием пищи:", Location = new Point(15, y), AutoSize = true });
            cmbMealType = new ComboBox { Location = new Point(180, y - 3), Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
            foreach (MealType m in Enum.GetValues(typeof(MealType))) cmbMealType.Items.Add(m);
            cmbMealType.SelectedIndex = 0;
            panel.Controls.Add(cmbMealType);

            y += 38;
            panel.Controls.Add(new Label { Text = "Диетический тег:", Location = new Point(15, y), AutoSize = true });
            cmbDishDiet = new ComboBox { Location = new Point(180, y - 3), Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
            foreach (DietaryTag t in Enum.GetValues(typeof(DietaryTag))) cmbDishDiet.Items.Add(t);
            cmbDishDiet.SelectedIndex = 0;
            panel.Controls.Add(cmbDishDiet);

            var grpIng = new GroupBox { Text = "Добавить ингредиент в состав", Location = new Point(15, y + 45), Size = new Size(430, 320) };

            grpIng.Controls.Add(new Label { Text = "Продукт:", Location = new Point(15, 30), AutoSize = true });
            txtIngName = new TextBox { Location = new Point(160, 27), Width = 240 };
            grpIng.Controls.Add(txtIngName);

            grpIng.Controls.Add(new Label { Text = "Ккал на 100г:", Location = new Point(15, 65), AutoSize = true });
            numKcal = new NumericUpDown { Location = new Point(160, 62), Width = 120, Maximum = 1000, DecimalPlaces = 1, Value = 150 };
            grpIng.Controls.Add(numKcal);

            grpIng.Controls.Add(new Label { Text = "Белки на 100г:", Location = new Point(15, 100), AutoSize = true });
            numProt = new NumericUpDown { Location = new Point(160, 97), Width = 120, Maximum = 100, DecimalPlaces = 1, Value = 15 };
            grpIng.Controls.Add(numProt);

            grpIng.Controls.Add(new Label { Text = "Жиры на 100г:", Location = new Point(15, 135), AutoSize = true });
            numFats = new NumericUpDown { Location = new Point(160, 132), Width = 120, Maximum = 100, DecimalPlaces = 1, Value = 5 };
            grpIng.Controls.Add(numFats);

            grpIng.Controls.Add(new Label { Text = "Углеводы на 100г:", Location = new Point(15, 170), AutoSize = true });
            numCarbs = new NumericUpDown { Location = new Point(160, 167), Width = 120, Maximum = 100, DecimalPlaces = 1, Value = 10 };
            grpIng.Controls.Add(numCarbs);

            grpIng.Controls.Add(new Label { Text = "Вес в блюде (г):", Location = new Point(15, 205), AutoSize = true });
            numWeight = new NumericUpDown { Location = new Point(160, 202), Width = 120, Minimum = 1, Maximum = 2000, Value = 150 };
            grpIng.Controls.Add(numWeight);

            grpIng.Controls.Add(new Label { Text = "Аллерген:", Location = new Point(15, 240), AutoSize = true });
            cmbIngAllergen = new ComboBox { Location = new Point(160, 237), Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbIngAllergen.Items.AddRange(new object[] { "Нет", "Лактоза", "Глютен", "Орехи", "Рыба", "Яйца" });
            cmbIngAllergen.SelectedIndex = 0;
            grpIng.Controls.Add(cmbIngAllergen);

            var btnAddIng = new Button { Text = "Добавить ингредиент в список", Location = new Point(15, 275), Width = 385, Height = 32 };
            btnAddIng.Click += BtnAddIngredient_Click;
            grpIng.Controls.Add(btnAddIng);

            panel.Controls.Add(grpIng);


            panel.Controls.Add(new Label { Text = "Состав нового блюда:", Location = new Point(470, 15), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) });
            lstAddedIngredients = new ListBox { Location = new Point(470, 42), Size = new Size(450, 380) };
            panel.Controls.Add(lstAddedIngredients);

            var btnSaveDish = new Button
            {
                Text = "Сохранить блюдо",
                Location = new Point(470, 440),
                Size = new Size(450, 45),
                BackColor = Color.SeaGreen,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnSaveDish.Click += BtnSaveDish_Click;
            panel.Controls.Add(btnSaveDish);

            page.Controls.Add(panel);
            return page;
        }

        private void BtnAddIngredient_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtIngName.Text))
            {
                MessageBox.Show("Введите название продукта", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string? allergen = cmbIngAllergen.SelectedIndex == 0 ? null : cmbIngAllergen.SelectedItem?.ToString();

            var dishIng = new DishIngredient
            {
                Ingredient = new Ingredient
                {
                    Name = txtIngName.Text.Trim(),
                    CaloriesPer100g = (double)numKcal.Value,
                    ProteinsPer100g = (double)numProt.Value,
                    FatsPer100g = (double)numFats.Value,
                    CarbsPer100g = (double)numCarbs.Value,
                    AllergenTag = allergen
                },
                WeightGrams = (double)numWeight.Value
            };

            _draftIngredients.Add(dishIng);
            lstAddedIngredients.Items.Add($"{dishIng.Ingredient.Name} — {dishIng.WeightGrams} г ({dishIng.Ingredient.CaloriesPer100g} ккал/100г)");
            txtIngName.Clear();
        }

        private void BtnSaveDish_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtDishName.Text) || _draftIngredients.Count == 0)
            {
                MessageBox.Show("Укажите название блюда и добавьте хотя бы один ингредиент", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DishCreator creator = cmbDishType.SelectedIndex switch
            {
                0 => new HotDishCreator(180, 30),
                1 => new ColdSaladCreator("Оливковое масло"),
                _ => new BeverageCreator(300)
            };

            var dish = creator.CreateDish(
                txtDishName.Text.Trim(),
                (MealType)cmbMealType.SelectedItem!,
                (DietaryTag)cmbDishDiet.SelectedItem!);

            try
            {
                dish.AddIngredients(_draftIngredients);
                _dishRepo.Add(dish);

                _draftIngredients.Clear();
                lstAddedIngredients.Items.Clear();
                txtDishName.Clear();
                RefreshCatalogGrid();

                if (!_silentMode)
                {
                    MessageBox.Show($"Блюдо '{dish.Name}' сохранено", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                if (!_silentMode)
                {
                    MessageBox.Show($"Ошибка при сохранении блюда: {ex.Message}", "Ошибка БД", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }

        }

        //четвёртая вкладка (история меню)
        private TabPage BuildHistoryTab()
        {
            var page = new TabPage("История сохранённых меню");
            dgvSavedMenus = CreateStyledGrid();
            dgvSavedMenus.Dock = DockStyle.Fill;
            page.Controls.Add(dgvSavedMenus);
            return page;
        }

        private void RefreshHistoryGrid()
        {
            var menus = _menuRepo.GetAll();
            dgvSavedMenus.DataSource = menus.Select(m => new
            {
                ID = m.Id,
                Дата = m.Date.ToLocalTime().ToString("dd.MM.yyyy"),
                Ккал = Math.Round(m.GetTotalCalories(), 1),
                Белки = Math.Round(m.GetTotalProteins(), 1),
                Состав_меню = string.Join(Environment.NewLine, m.Dishes.Select(d => $"[{d.RecommendedMealType}] {d.Name}"))
            }).ToList();

            dgvSavedMenus.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvSavedMenus.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;

            if (dgvSavedMenus.Columns["Состав_меню"] != null)
            {
                dgvSavedMenus.Columns["Состав_меню"].FillWeight = 300;
            }
        }


        private static DataGridView CreateStyledGrid()
        {
            return new DataGridView
            {
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = Color.White,
                RowHeadersVisible = false
            };
        }
     

        private sealed class StrategyItem
        {
            public IMenuSelectionStrategy Strategy { get; }
            public StrategyItem(IMenuSelectionStrategy strategy) => Strategy = strategy;
            public override string ToString() => Strategy.Name;
        }
    }
    
    

    
}

