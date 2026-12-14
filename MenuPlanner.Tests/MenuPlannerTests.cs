using MenuPlanner;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Timers;

namespace MenuPlanner.Tests
{
    [TestFixture]
    public class MenuPlannerTests
    {
        private Ingredient _chicken = null!;
        private Ingredient _milk = null!;
        private Ingredient _oats = null!;
        private Ingredient _apple = null!;

        [SetUp]
        public void SetUp()
        {
            _chicken = new Ingredient
            {
                Id = 1,
                Name = "Куриная грудка",
                CaloriesPer100g = 165,
                ProteinsPer100g = 31,
                FatsPer100g = 3.6,
                CarbsPer100g = 0
            };

            _milk = new Ingredient
            {
                Id = 2,
                Name = "Молоко",
                CaloriesPer100g = 60,
                ProteinsPer100g = 3.2,
                FatsPer100g = 3.2,
                CarbsPer100g = 4.7,
                AllergenTag = "Лактоза"
            };

            _oats = new Ingredient
            {
                Id = 3,
                Name = "Овсянка",
                CaloriesPer100g = 350,
                ProteinsPer100g = 12,
                FatsPer100g = 6,
                CarbsPer100g = 60,
                AllergenTag = "Глютен"
            };

            _apple = new Ingredient
            {
                Id = 4,
                Name = "Яблоко",
                CaloriesPer100g = 52,
                ProteinsPer100g = 0.3,
                FatsPer100g = 0.2,
                CarbsPer100g = 14
            };
        }

        //фабричный метод + полиморфизм
        [Test]
        public void ColdSalad_GetTotalCalories_IncludesDressingCalories()
        {
            
            DishCreator saladCreator = new ColdSaladCreator("Оливковое масло");
            var salad = saladCreator.CreateDish("Яблочный салат", MealType.Snack, DietaryTag.Vegan);
            salad.AddIngredient(new DishIngredient { Ingredient = _apple, WeightGrams = 100 }); 

            double calories = salad.GetTotalCalories();

            
            Assert.That(salad, Is.InstanceOf<ColdSalad>());
            Assert.That(calories, Is.EqualTo(97.0).Within(0.01));
        }

        //одиночка
        [Test]
        public void PlannerConfiguration_GetInstance_ReturnsSameInstance()
        {
           
            var config1 = PlannerConfiguration.GetInstance();
            var config2 = PlannerConfiguration.GetInstance();

           
            Assert.That(config1, Is.SameAs(config2));
            Assert.That(config1.DefaultDailyCalories, Is.EqualTo(2000.0));
        }

        //строитель
        [Test]
        public void MenuDirector_ConstructBasicMenu_BuildsThreeMealsAndResetsBuilder()
        {
            
            var builder = new StandardDailyMenuBuilder();
            var director = new MenuDirector(builder);
            var breakfast = new HotDish { Name = "Каша", RecommendedMealType = MealType.Breakfast };
            var lunch = new HotDish { Name = "Курица", RecommendedMealType = MealType.Lunch };
            var dinner = new ColdSalad { Name = "Салат", RecommendedMealType = MealType.Dinner };
            var date = new DateTime(2026, 12, 10);

          
            director.ConstructBasicMenu(date, breakfast, lunch, dinner);
            var menu = builder.GetResult();
            var emptyNextMenu = builder.GetResult();

          
            Assert.That(menu.Date, Is.EqualTo(date));
            Assert.That(menu.Dishes.Count, Is.EqualTo(3));
            Assert.That(emptyNextMenu.Dishes.Count, Is.EqualTo(0));
        }

        //цепочка обязанностей
        [Test]
        public void DietaryChain_DishWithExcludedAllergen_RejectsDishWithReason()
        {
            
            var allergenHandler = new AllergenCheckHandler();
            var tagHandler = new DietaryTagCheckHandler();
            allergenHandler.SetNextHandler(tagHandler);

            var porridge = new HotDish { Name = "Молочная каша", Tag = DietaryTag.Vegetarian };
            porridge.AddIngredient(new DishIngredient { Ingredient = _milk, WeightGrams = 200 });

            var constraints = new UserDietaryConstraints
            {
                ExcludedAllergens = new List<string> { "Лактоза" }
            };

           
            bool isAllowed = allergenHandler.Handle(porridge, constraints, out string rejectReason);

           
            Assert.That(isAllowed, Is.False);
            Assert.That(rejectReason, Does.Contain("Лактоза"));
        }

        //стратегия + moq
        [Test]
        public void MenuPlannerService_CreateMenuForDay_SelectsLowestCalorieDishesAndFiltersAllergens()
        {
           
            var milkPorridge = new HotDish { Id = 1, Name = "Каша на молоке", RecommendedMealType = MealType.Breakfast, Tag = DietaryTag.Vegetarian };
            milkPorridge.AddIngredient(new DishIngredient { Ingredient = _milk, WeightGrams = 200 });

            var appleBreakfast = new HotDish { Id = 2, Name = "Печёное яблоко", RecommendedMealType = MealType.Breakfast, Tag = DietaryTag.Vegan };
            appleBreakfast.AddIngredient(new DishIngredient { Ingredient = _apple, WeightGrams = 150 }); 

            var heavyOats = new HotDish { Id = 3, Name = "Овсянка", RecommendedMealType = MealType.Breakfast, Tag = DietaryTag.Vegan };
            heavyOats.AddIngredient(new DishIngredient { Ingredient = _oats, WeightGrams = 100 });

            var chickenLunch = new HotDish { Id = 4, Name = "Куриная грудка", RecommendedMealType = MealType.Lunch, Tag = DietaryTag.GlutenFree };
            chickenLunch.AddIngredient(new DishIngredient { Ingredient = _chicken, WeightGrams = 200 });

            var mockRepo = new Mock<IDishRepository>();
            mockRepo.Setup(r => r.GetAll()).Returns(new List<Dish> { milkPorridge, appleBreakfast, heavyOats, chickenLunch });

            var service = new MenuPlannerService(mockRepo.Object, new WeightLossSelectionStrategy());
            var constraints = new UserDietaryConstraints
            {
                MaxDailyCalories = 1500,
                ExcludedAllergens = new List<string> { "Лактоза" }
            };

           
            var menu = service.CreateMenuForDay(DateTime.Today, constraints, out var rejected);

           
            Assert.That(rejected.Count, Is.EqualTo(1));
            Assert.That(menu.Dishes.Count, Is.EqualTo(2));
            Assert.That(menu.Dishes[0].Name, Is.EqualTo("Печёное яблоко"));
            Assert.That(menu.Dishes[1].Name, Is.EqualTo("Куриная грудка"));
            mockRepo.Verify(r => r.GetAll(), Times.Once);
        }

        //итератор
        [Test]
        public void GenerateShoppingList_CombinesSameIngredientsAcrossDishes()
        {
           
            var mockRepo = new Mock<IDishRepository>();
            var service = new MenuPlannerService(mockRepo.Object, new WeightLossSelectionStrategy());

            var dish1 = new HotDish { Name = "Завтрак с яблоком" };
            dish1.AddIngredient(new DishIngredient { Ingredient = _apple, WeightGrams = 100 });

            var dish2 = new ColdSalad { Name = "Перекус с яблоком" };
            dish2.AddIngredient(new DishIngredient { Ingredient = _apple, WeightGrams = 150 });

            var menu = new DailyMenu();
            menu.AddDish(dish1);
            menu.AddDish(dish2);


            ShoppingList list = service.GenerateShoppingList(menu);
            IIterator<ShoppingListItem> iterator = list.GetIterator();

          
            Assert.That(list.Count, Is.EqualTo(1));
            Assert.That(iterator.HasNext(), Is.True);

            var item = iterator.Next();
            Assert.That(item.IngredientName, Is.EqualTo("Яблоко"));
            Assert.That(item.TotalWeightGrams, Is.EqualTo(250.0));
            Assert.That(item.UsedInDishes.Count, Is.EqualTo(2));
            Assert.That(iterator.HasNext(), Is.False);
        }

        //прокси
        [Test]
        public void CachedDishRepositoryProxy_CachesGetAll_AndInvalidatesOnAdd()
        {
           
            var mockRealRepo = new Mock<IDishRepository>();
            mockRealRepo.Setup(r => r.GetAll()).Returns(new List<Dish>
            {
                new HotDish { Name = "Курица" }
            });

            var proxy = new CachedDishRepositoryProxy(mockRealRepo.Object);

           
            var firstCall = proxy.GetAll();
            var secondCall = proxy.GetAll();
            proxy.Add(new Beverage { Name = "Смузи" });
            var thirdCall = proxy.GetAll();

            
            Assert.That(firstCall.Count, Is.EqualTo(1));
            Assert.That(secondCall.Count, Is.EqualTo(1));
            Assert.That(thirdCall.Count, Is.EqualTo(1));
            mockRealRepo.Verify(r => r.GetAll(), Times.Exactly(2));
            mockRealRepo.Verify(r => r.Add(It.IsAny<Dish>()), Times.Once);
        }

        [Test]
        public void MuscleGainStrategy_SelectsFittingProteinDish_WhenTopProteinExceedsRemainingCalories()
        {
            var heavyProtein = new Ingredient { Name = "Говядина", CaloriesPer100g = 250, ProteinsPer100g = 26, FatsPer100g = 15, CarbsPer100g = 0 };
            var lightProtein = new Ingredient { Name = "Треска", CaloriesPer100g = 100, ProteinsPer100g = 20, FatsPer100g = 1, CarbsPer100g = 0 };

            var breakfast = new HotDish { Id = 1, Name = "Плотный завтрак", RecommendedMealType = MealType.Breakfast };
            breakfast.AddIngredient(new DishIngredient { Ingredient = heavyProtein, WeightGrams = 280 }); 

            var heavyLunch = new HotDish { Id = 2, Name = "Жирный стейк", RecommendedMealType = MealType.Lunch };
            heavyLunch.AddIngredient(new DishIngredient { Ingredient = heavyProtein, WeightGrams = 200 });

            var lightLunch = new HotDish { Id = 3, Name = "Лёгкая треска", RecommendedMealType = MealType.Lunch };
            lightLunch.AddIngredient(new DishIngredient { Ingredient = lightProtein, WeightGrams = 200 }); 

            var strategy = new MuscleGainSelectionStrategy();
            var constraints = new UserDietaryConstraints { MaxDailyCalories = 1000 };

            var selected = strategy.SelectDishes(new List<Dish> { breakfast, heavyLunch, lightLunch }, constraints);

            Assert.That(selected.Count, Is.EqualTo(2));
            Assert.That(selected[0].Name, Is.EqualTo("Плотный завтрак"));
            Assert.That(selected[1].Name, Is.EqualTo("Лёгкая треска"));
        }

    }

    [TestFixture]
    public class MenuPlannerIntegrationTests
    {
        private DbContextOptions<AppDbContext> _dbOptions = null!;

        [SetUp]
        public void SetUp()
        {
            _dbOptions = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
        }

        [Test]
        public void ProxyAndEfDishRepository_AddAndGetAll_PersistsDishesAndUpdatesCache()
        {
            using var context = new AppDbContext(_dbOptions);
            var realRepo = new EfDishRepository(context);
            var proxy = new CachedDishRepositoryProxy(realRepo);

            var product = new Ingredient
            {
                Name = "Творог",
                CaloriesPer100g = 120,
                ProteinsPer100g = 18,
                FatsPer100g = 5,
                CarbsPer100g = 3
            };

            var hotDish = new HotDish
            {
                Name = "Творожная запеканка",
                RecommendedMealType = MealType.Breakfast,
                Tag = DietaryTag.Vegetarian
            };
            hotDish.AddIngredient(new DishIngredient { Ingredient = product, WeightGrams = 150 });

            var salad = new ColdSaladCreator("Оливковое масло")
                .CreateDish("Овощной салат", MealType.Dinner, DietaryTag.Vegan);

            var initialDishes = proxy.GetAll();
            initialDishes.Add(hotDish);
            var stillEmptyCache = proxy.GetAll();

            proxy.Add(hotDish);
            proxy.Add(salad);
            var updatedDishes = proxy.GetAll();

            Assert.That(stillEmptyCache.Count, Is.EqualTo(0));
            Assert.That(updatedDishes.Count, Is.EqualTo(2));
            Assert.That(updatedDishes, Has.Some.InstanceOf<HotDish>());
            Assert.That(updatedDishes, Has.Some.InstanceOf<ColdSalad>());
            Assert.That(updatedDishes.Find(d => d.Name == "Творожная запеканка")!.Ingredients.Count, Is.EqualTo(1));
        }

        [Test]
        public void EfMenuRepository_SaveAndGetAll_PersistsDailyMenuWithDishes()
        {
            using var context = new AppDbContext(_dbOptions);
            var dishRepo = new EfDishRepository(context);
            var menuRepo = new EfMenuRepository(context);

            var drink = new BeverageCreator(300)
                .CreateDish("Ягодный морс", MealType.Snack, DietaryTag.Vegan);
            dishRepo.Add(drink);

            var menu = new DailyMenu { Date = new DateTime(2026, 12, 11) };
            menu.AddDish(drink);

            menuRepo.Save(menu);
            var savedMenus = menuRepo.GetAll();

            Assert.That(savedMenus.Count, Is.EqualTo(1));
            Assert.That(savedMenus[0].Date.Date, Is.EqualTo(new DateTime(2026, 12, 11)));
            Assert.That(savedMenus[0].Dishes.Count, Is.EqualTo(1));
            Assert.That(savedMenus[0].Dishes[0].Name, Is.EqualTo("Ягодный морс"));
        }
    }
    [TestFixture]
    public class MenuPlannerEndToEndTests
    {
        private DbContextOptions<AppDbContext> _dbOptions = null!;

        [SetUp]
        public void SetUp()
        {
            _dbOptions = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
        }

        [Test]
        public void EndToEnd_FullUserFlow_CreatesDishesPlansMenuBuildsShoppingListAndSavesHistory()
        {
            using var db = new AppDbContext(_dbOptions);
            IDishRepository dishes = new CachedDishRepositoryProxy(new EfDishRepository(db));
            IMenuRepository menus = new EfMenuRepository(db);

            var dairy = new Ingredient { Name = "Кефир", CaloriesPer100g = 50, ProteinsPer100g = 3, FatsPer100g = 2, CarbsPer100g = 4, AllergenTag = "Лактоза" };
            var grain = new Ingredient { Name = "Киноа", CaloriesPer100g = 360, ProteinsPer100g = 14, FatsPer100g = 6, CarbsPer100g = 64 };
            var veg = new Ingredient { Name = "Шпинат", CaloriesPer100g = 23, ProteinsPer100g = 2.9, FatsPer100g = 0.4, CarbsPer100g = 3.6 };

            var hotFactory = new HotDishCreator(190, 20);
            var saladFactory = new ColdSaladCreator("Оливковое масло");

            var rejectedDish = hotFactory.CreateDish("Кефирный пудинг", MealType.Breakfast, DietaryTag.Vegetarian);
            rejectedDish.AddIngredient(new DishIngredient { Ingredient = dairy, WeightGrams = 150 });

            var morningDish = hotFactory.CreateDish("Киноа со шпинатом", MealType.Breakfast, DietaryTag.Vegan);
            morningDish.AddIngredient(new DishIngredient { Ingredient = grain, WeightGrams = 100 });
            morningDish.AddIngredient(new DishIngredient { Ingredient = veg, WeightGrams = 50 });

            var eveningSalad = saladFactory.CreateDish("Зелёный салат", MealType.Dinner, DietaryTag.Vegan);
            eveningSalad.AddIngredient(new DishIngredient { Ingredient = veg, WeightGrams = 100 });

            dishes.Add(rejectedDish);
            dishes.Add(morningDish);
            dishes.Add(eveningSalad);

            var planner = new MenuPlannerService(dishes, new WeightLossSelectionStrategy());
            var limits = new UserDietaryConstraints
            {
                MaxDailyCalories = 1400,
                ExcludedAllergens = new List<string> { "Лактоза" }
            };

            var dayPlan = planner.CreateMenuForDay(new DateTime(2026, 12, 12), limits, out var rejectedList);
            var cart = planner.GenerateShoppingList(dayPlan);

            var cartItems = new List<ShoppingListItem>();
            var iter = cart.GetIterator();
            while (iter.HasNext())
            {
                cartItems.Add(iter.Next());
            }

            menus.Save(dayPlan);
            var storedHistory = menus.GetAll();

            Assert.That(rejectedList.Count, Is.EqualTo(1));
            Assert.That(dayPlan.Dishes.Count, Is.EqualTo(2));
            Assert.That(cartItems.Find(x => x.IngredientName == "Шпинат")!.TotalWeightGrams, Is.EqualTo(150.0));
            Assert.That(cartItems.Exists(x => x.IngredientName == "Оливковое масло"), Is.True);
            Assert.That(storedHistory.Count, Is.EqualTo(1));
            Assert.That(storedHistory[0].Dishes.Count, Is.EqualTo(2));
        }
        [Test]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void EndToEnd_MainFormAndProgramSeed_GeneratesAndSavesMenuViaUI()
        {
            using var db = new AppDbContext(_dbOptions);
            IDishRepository dishRepo = new CachedDishRepositoryProxy(new EfDishRepository(db));
            IMenuRepository menuRepo = new EfMenuRepository(db);

            Program.SeedInitialDishesIfEmpty(dishRepo);

            using var form = new MainForm(dishRepo, menuRepo, silentMode: true);
            form.Show();
            var btnGenerate = FindControlByText<System.Windows.Forms.Button>(form, "Подобрать меню и сохранить");
            Assert.That(btnGenerate, Is.Not.Null);

            btnGenerate!.PerformClick();

            var savedMenus = menuRepo.GetAll();
            Assert.That(savedMenus.Count, Is.EqualTo(1));
            Assert.That(savedMenus[0].Dishes.Count, Is.GreaterThan(0));
        }

        [Test]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void EndToEnd_RealPostgreSqlAndMainForm_FullCycle()
        {
            using var pgContext = new AppDbContext();
            try
            {
                if (!pgContext.Database.CanConnect())
                {
                    Assert.Ignore("PostgreSQL недоступен в текущей среде тестирования.");
                }
            }
            catch (Exception ex)
            {
                Assert.Ignore($"PostgreSQL недоступен: {ex.Message}");
            }

            pgContext.Database.EnsureCreated();
            IDishRepository dishRepo = new CachedDishRepositoryProxy(new EfDishRepository(pgContext));
            IMenuRepository menuRepo = new EfMenuRepository(pgContext);

            Program.SeedInitialDishesIfEmpty(dishRepo);
            int beforeCount = menuRepo.GetAll().Count;

            using var form = new MainForm(dishRepo, menuRepo, silentMode: true);
            form.Show();
            var btnGenerate = FindControlByText<System.Windows.Forms.Button>(form, "Подобрать меню и сохранить");
            btnGenerate!.PerformClick();

            int afterCount = menuRepo.GetAll().Count;
            Assert.That(afterCount, Is.EqualTo(beforeCount + 1));
        }

        private static T? FindControlByText<T>(System.Windows.Forms.Control root, string text) where T : System.Windows.Forms.Control
        {
            foreach (System.Windows.Forms.Control child in root.Controls)
            {
                if (child is T typed && typed.Text == text)
                    return typed;

                var found = FindControlByText<T>(child, text);
                if (found != null)
                    return found;
            }
            return null;
        }


    }

}
