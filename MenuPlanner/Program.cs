using System;
using System.Windows.Forms;

namespace MenuPlanner
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetHighDpiMode(HighDpiMode.SystemAware);


            using var context = new AppDbContext();
            context.Database.EnsureCreated();

            IDishRepository baseRepository = new EfDishRepository(context);
            IDishRepository dishRepository = new CachedDishRepositoryProxy(baseRepository);
            var menuRepository = new EfMenuRepository(context);

            SeedInitialDishesIfEmpty(dishRepository);

            Application.Run(new MainForm(dishRepository, menuRepository));
        }

        private static void SeedInitialDishesIfEmpty(IDishRepository repo)
        {
            if (repo.GetAll().Count > 0) return;

            DishCreator hotCreator = new HotDishCreator(180, 25);
            DishCreator saladCreator = new ColdSaladCreator("Оливковое масло");
            DishCreator drinkCreator = new BeverageCreator(300);

            //создание продуктов с учётом их кбжу

            var oats = new Ingredient { Name = "Овсяные хлопья", CaloriesPer100g = 350, ProteinsPer100g = 12, FatsPer100g = 6, CarbsPer100g = 60, AllergenTag = "Глютен" };
            var milk = new Ingredient { Name = "Молоко коровье", CaloriesPer100g = 60, ProteinsPer100g = 3.2, FatsPer100g = 3.2, CarbsPer100g = 4.7, AllergenTag = "Лактоза" };
            var yogurt = new Ingredient { Name = "Йогурт греческий", CaloriesPer100g = 75, ProteinsPer100g = 8, FatsPer100g = 2, CarbsPer100g = 4.5, AllergenTag = "Лактоза" };
            var eggs = new Ingredient { Name = "Яйцо куриное", CaloriesPer100g = 155, ProteinsPer100g = 13, FatsPer100g = 11, CarbsPer100g = 1.1, AllergenTag = "Яйца" };
            var walnuts = new Ingredient { Name = "Грецкий орех", CaloriesPer100g = 654, ProteinsPer100g = 15, FatsPer100g = 65, CarbsPer100g = 7, AllergenTag = "Орехи" };
            var salmon = new Ingredient { Name = "Филе лосося", CaloriesPer100g = 208, ProteinsPer100g = 20, FatsPer100g = 13, CarbsPer100g = 0, AllergenTag = "Рыба" };

            var chicken = new Ingredient { Name = "Куриная грудка", CaloriesPer100g = 165, ProteinsPer100g = 31, FatsPer100g = 3.6, CarbsPer100g = 0 };
            var buckwheat = new Ingredient { Name = "Гречка", CaloriesPer100g = 343, ProteinsPer100g = 12.6, FatsPer100g = 3.3, CarbsPer100g = 62 };
            var rice = new Ingredient { Name = "Рис бурый", CaloriesPer100g = 330, ProteinsPer100g = 7.5, FatsPer100g = 2.6, CarbsPer100g = 72 };
            var cucumber = new Ingredient { Name = "Огурец", CaloriesPer100g = 15, ProteinsPer100g = 0.8, FatsPer100g = 0.1, CarbsPer100g = 2.8 };
            var tomato = new Ingredient { Name = "Помидор", CaloriesPer100g = 20, ProteinsPer100g = 1.1, FatsPer100g = 0.2, CarbsPer100g = 3.7 };
            var apple = new Ingredient { Name = "Яблоко", CaloriesPer100g = 52, ProteinsPer100g = 0.3, FatsPer100g = 0.2, CarbsPer100g = 14 };
            var banana = new Ingredient { Name = "Банан", CaloriesPer100g = 89, ProteinsPer100g = 1.1, FatsPer100g = 0.3, CarbsPer100g = 22.8 };

            var b1 = hotCreator.CreateDish("Овсяная каша на молоке", MealType.Breakfast, DietaryTag.Vegetarian);
            b1.Ingredients.Add(new DishIngredient { Ingredient = oats, WeightGrams = 80 });
            b1.Ingredients.Add(new DishIngredient { Ingredient = milk, WeightGrams = 200 });

            var b2 = hotCreator.CreateDish("Омлет с помидорами", MealType.Breakfast, DietaryTag.GlutenFree);
            b2.Ingredients.Add(new DishIngredient { Ingredient = eggs, WeightGrams = 150 });
            b2.Ingredients.Add(new DishIngredient { Ingredient = tomato, WeightGrams = 80 });

            var b3 = hotCreator.CreateDish("Гречневая каша с яблоком", MealType.Breakfast, DietaryTag.Vegan);
            b3.Ingredients.Add(new DishIngredient { Ingredient = buckwheat, WeightGrams = 90 });
            b3.Ingredients.Add(new DishIngredient { Ingredient = apple, WeightGrams = 100 });

            var l1 = hotCreator.CreateDish("Куриная грудка с гречкой", MealType.Lunch, DietaryTag.GlutenFree);
            l1.Ingredients.Add(new DishIngredient { Ingredient = chicken, WeightGrams = 200 });
            l1.Ingredients.Add(new DishIngredient { Ingredient = buckwheat, WeightGrams = 120 });

            var l2 = hotCreator.CreateDish("Лосось запеченный с рисом", MealType.Lunch, DietaryTag.GlutenFree);
            l2.Ingredients.Add(new DishIngredient { Ingredient = salmon, WeightGrams = 180 });
            l2.Ingredients.Add(new DishIngredient { Ingredient = rice, WeightGrams = 130 });

            var d1 = saladCreator.CreateDish("Салат с курицей и йогуртом", MealType.Dinner, DietaryTag.GlutenFree);
            d1.Ingredients.Add(new DishIngredient { Ingredient = chicken, WeightGrams = 150 });
            d1.Ingredients.Add(new DishIngredient { Ingredient = cucumber, WeightGrams = 120 });
            d1.Ingredients.Add(new DishIngredient { Ingredient = yogurt, WeightGrams = 60 });

            var d2 = saladCreator.CreateDish("Овощной салат с огурцами", MealType.Dinner, DietaryTag.Vegan);
            d2.Ingredients.Add(new DishIngredient { Ingredient = cucumber, WeightGrams = 150 });
            d2.Ingredients.Add(new DishIngredient { Ingredient = tomato, WeightGrams = 150 });

            var s1 = saladCreator.CreateDish("Яблоко с грецкими орехами", MealType.Snack, DietaryTag.Vegan);
            s1.Ingredients.Add(new DishIngredient { Ingredient = apple, WeightGrams = 150 });
            s1.Ingredients.Add(new DishIngredient { Ingredient = walnuts, WeightGrams = 30 });

            var s2 = drinkCreator.CreateDish("Бананово-яблочный смузи", MealType.Snack, DietaryTag.Vegan);
            s2.Ingredients.Add(new DishIngredient { Ingredient = banana, WeightGrams = 120 });
            s2.Ingredients.Add(new DishIngredient { Ingredient = apple, WeightGrams = 130 });

            //сохранение

            repo.Add(b1); repo.Add(b2); repo.Add(b3);
            repo.Add(l1); repo.Add(l2);
            repo.Add(d1); repo.Add(d2);
            repo.Add(s1); repo.Add(s2);
        }
    }
}
