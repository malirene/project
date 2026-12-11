using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Policy;

namespace MenuPlanner
{
    public class MenuPlannerService
    {
        private readonly IDishRepository _repository;
        private IMenuSelectionStrategy _strategy;
        private readonly IDietaryHandler _validationChain;

        public MenuPlannerService(IDishRepository repository, IMenuSelectionStrategy strategy)
        {
            _repository = repository;
            _strategy = strategy;

            //цепочка обязанностей. сначала проверяются аллергены, потом тип диеты и затем проверка лимита калорий
            var allergenHandler = new AllergenCheckHandler();
            var tagHandler = new DietaryTagCheckHandler();
            var calorieHandler = new CalorieLimitCheckHandler();

            allergenHandler.SetNextHandler(tagHandler);
            tagHandler.SetNextHandler(calorieHandler);

            _validationChain = allergenHandler;
        }

        public void SetStrategy(IMenuSelectionStrategy strategy)
        {
            _strategy = strategy;
        }
        //главный метод подбора меню
        public DailyMenu CreateMenuForDay(DateTime date, UserDietaryConstraints constraints, out List<string> rejectedMessages)
        {
            rejectedMessages = new List<string>();
            var allDishes = _repository.GetAll();
            var allowedDishes = new List<Dish>();
            //цепочка обязанностей. каждое блюдо проходит через фильтры
            foreach (var dish in allDishes)
            {
                if (_validationChain.Handle(dish, constraints, out string error))
                {
                    allowedDishes.Add(dish);
                }
                else
                {
                    rejectedMessages.Add(error);
                }
            }

            var selectedDishes = _strategy.SelectDishes(allowedDishes, constraints);

            var builder = new StandardDailyMenuBuilder();
            builder.BuildDate(date);

            foreach (var dish in selectedDishes)
            {
                switch (dish.RecommendedMealType)
                {
                    case MealType.Breakfast:
                        builder.BuildBreakfast(dish);
                        break;
                    case MealType.Lunch:
                        builder.BuildLunch(dish);
                        break;
                    case MealType.Dinner:
                        builder.BuildDinner(dish);
                        break;
                    case MealType.Snack:
                        builder.BuildSnack(dish);
                        break;
                }
            }

            return builder.GetResult();
        }

        // Собираем все продукты из выбранных блюд на день и суммируем их вес
        public ShoppingList GenerateShoppingList(DailyMenu menu)
        {
            var grouped = new Dictionary<string, ShoppingListItem>(StringComparer.OrdinalIgnoreCase);

            foreach (var dish in menu.Dishes)
            {
                foreach (var item in dish.Ingredients)
                {
                    string productName = item.Ingredient.Name;

                    if (!grouped.TryGetValue(productName, out var listItem))
                    {
                        listItem = new ShoppingListItem
                        {
                            IngredientName = productName,
                            TotalWeightGrams = 0
                        };
                        grouped[productName] = listItem;
                    }

                    listItem.TotalWeightGrams += item.WeightGrams;

                    if (!listItem.UsedInDishes.Contains(dish.Name))
                    {
                        listItem.UsedInDishes.Add(dish.Name);
                    }
                }
            }
            //добавление отсортированных позиций в ShoppingList
            var shoppingList = new ShoppingList();
            foreach (var item in grouped.Values.OrderBy(i => i.IngredientName))
            {
                shoppingList.Add(item);
            }

            return shoppingList;
        }
    }
   
}
