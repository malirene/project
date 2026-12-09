using MenuPlanner;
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
            salad.Ingredients.Add(new DishIngredient { Ingredient = _apple, WeightGrams = 100 }); 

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
            porridge.Ingredients.Add(new DishIngredient { Ingredient = _milk, WeightGrams = 200 });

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
            milkPorridge.Ingredients.Add(new DishIngredient { Ingredient = _milk, WeightGrams = 200 });

            var appleBreakfast = new HotDish { Id = 2, Name = "Печёное яблоко", RecommendedMealType = MealType.Breakfast, Tag = DietaryTag.Vegan };
            appleBreakfast.Ingredients.Add(new DishIngredient { Ingredient = _apple, WeightGrams = 150 }); 

            var heavyOats = new HotDish { Id = 3, Name = "Овсянка", RecommendedMealType = MealType.Breakfast, Tag = DietaryTag.Vegan };
            heavyOats.Ingredients.Add(new DishIngredient { Ingredient = _oats, WeightGrams = 100 });

            var chickenLunch = new HotDish { Id = 4, Name = "Куриная грудка", RecommendedMealType = MealType.Lunch, Tag = DietaryTag.GlutenFree };
            chickenLunch.Ingredients.Add(new DishIngredient { Ingredient = _chicken, WeightGrams = 200 });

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
            dish1.Ingredients.Add(new DishIngredient { Ingredient = _apple, WeightGrams = 100 });

            var dish2 = new ColdSalad { Name = "Перекус с яблоком" };
            dish2.Ingredients.Add(new DishIngredient { Ingredient = _apple, WeightGrams = 150 });

            var menu = new DailyMenu { Dishes = new List<Dish> { dish1, dish2 } };

           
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
    }
}
