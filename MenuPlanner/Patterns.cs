using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace MenuPlanner
{
    // реализация singleton - одиночка
    public class PlannerConfiguration
    {
        private static PlannerConfiguration? _instance;

        public string ConnectionString { get; set; }
        public double DefaultDailyCalories { get; set; }

        private PlannerConfiguration()
        {
            ConnectionString = "Host=localhost;Port=5433;Database=MenuPlanner;Username=postgres;Password=MenuPlanner;";
            DefaultDailyCalories = 2000.0;
        }

        public static PlannerConfiguration GetInstance()
        {
            if (_instance == null)
            {
                _instance = new PlannerConfiguration();
            }
            return _instance;
        }
    }

    //factory method - фабричный метод
    public abstract class DishCreator
    {
        public abstract Dish CreateDish(string name, MealType mealType, DietaryTag tag);

        public Dish CreateWithLog(string name, MealType mealType, DietaryTag tag)
        {
            Dish dish = CreateDish(name, mealType, tag);
            Debug.WriteLine($"Создано блюдо: {dish.Name} ({dish.GetType().Name})");
            return dish;
        }
    }

    public class HotDishCreator : DishCreator
    {
        private readonly int _temperature;
        private readonly int _minutes;

        public HotDishCreator(int temperature = 180, int minutes = 30)
        {
            _temperature = temperature;
            _minutes = minutes;
        }

        public override Dish CreateDish(string name, MealType mealType, DietaryTag tag)
        {
            return new HotDish
            {
                Name = name,
                RecommendedMealType = mealType,
                Tag = tag,
                CookingTemperature = _temperature,
                CookingTimeMinutes = _minutes
            };
        }
    }

    public class ColdSaladCreator : DishCreator
    {
        private readonly string _dressing;

        public ColdSaladCreator(string dressing = "Оливковое масло")
        {
            _dressing = dressing;
        }

        public override Dish CreateDish(string name, MealType mealType, DietaryTag tag)
        {
            var salad = new ColdSalad
            {
                Name = name,
                RecommendedMealType = mealType,
                Tag = tag,
                DressingType = _dressing
            };

            if (!string.IsNullOrWhiteSpace(_dressing) &&
                !_dressing.Equals("Без заправки", StringComparison.OrdinalIgnoreCase))
            {
                salad.AddIngredient(new DishIngredient
                {
                    Ingredient = new Ingredient
                    {
                        Name = _dressing,
                        CaloriesPer100g = 900.0, 
                        ProteinsPer100g = 0.0,
                        FatsPer100g = 100.0,   
                        CarbsPer100g = 0.0
                    },
                    WeightGrams = 5.0
                });
            }

            return salad;
        }
    }


    public class BeverageCreator : DishCreator
    {
        private readonly int _volumeMl;

        public BeverageCreator(int volumeMl = 250)
        {
            _volumeMl = volumeMl;
        }

        public override Dish CreateDish(string name, MealType mealType, DietaryTag tag)
        {
            return new Beverage
            {
                Name = name,
                RecommendedMealType = mealType,
                Tag = tag,
                VolumeMl = _volumeMl
            };
        }
    }

    //Builder - строитель
    public interface IDailyMenuBuilder
    {
        void BuildDate(DateTime date);
        void BuildBreakfast(Dish breakfast);
        void BuildLunch(Dish lunch);
        void BuildDinner(Dish dinner);
        void BuildSnack(Dish snack);
        DailyMenu GetResult();
    }

    public class StandardDailyMenuBuilder : IDailyMenuBuilder
    {
        private DailyMenu _menu;

        public StandardDailyMenuBuilder()
        {
            _menu = new DailyMenu { Date = DateTime.Today };
        }

        public void BuildDate(DateTime date)
        {
            _menu.Date = date;
        }

        public void BuildBreakfast(Dish breakfast)
        {
            _menu.AddDish(breakfast);
        }

        public void BuildLunch(Dish lunch)
        {
            _menu.AddDish(lunch);
        }

        public void BuildDinner(Dish dinner)
        {
            _menu.AddDish(dinner);
        }

        public void BuildSnack(Dish snack)
        {
            _menu.AddDish(snack);
        }


        public DailyMenu GetResult()
        {
            DailyMenu result = _menu;
            _menu = new DailyMenu { Date = DateTime.Today };
            return result;
        }
    }

    public class MenuDirector
    {
        private readonly IDailyMenuBuilder _builder;

        public MenuDirector(IDailyMenuBuilder builder)
        {
            _builder = builder;
        }

        public void ConstructBasicMenu(DateTime date, Dish breakfast, Dish lunch, Dish dinner)
        {
            _builder.BuildDate(date);
            _builder.BuildBreakfast(breakfast);
            _builder.BuildLunch(lunch);
            _builder.BuildDinner(dinner);
        }

        public void ConstructFullMenu(DateTime date, Dish breakfast, Dish lunch, Dish dinner, Dish snack)
        {
            _builder.BuildDate(date);
            _builder.BuildBreakfast(breakfast);
            _builder.BuildLunch(lunch);
            _builder.BuildDinner(dinner);
            _builder.BuildSnack(snack);
        }
    }

    //strategy - стратегия
    public interface IMenuSelectionStrategy
    {
        string Name { get; }
        List<Dish> SelectDishes(List<Dish> availableDishes, UserDietaryConstraints constraints);
    }

    public class WeightLossSelectionStrategy : IMenuSelectionStrategy
    {
        public string Name => "Снижение веса";

        public List<Dish> SelectDishes(List<Dish> availableDishes, UserDietaryConstraints constraints)
        {
            var selected = new List<Dish>();
            double currentCalories = 0;

            foreach (MealType mealType in Enum.GetValues(typeof(MealType)))
            {
                var candidate = availableDishes
                    .Where(d => d.RecommendedMealType == mealType)
                    .OrderBy(d => d.GetTotalCalories())
                    .FirstOrDefault();

                if (candidate != null && currentCalories + candidate.GetTotalCalories() <= constraints.MaxDailyCalories)
                {
                    selected.Add(candidate);
                    currentCalories += candidate.GetTotalCalories();
                }
            }
            return selected;
        }
    }

    public class MuscleGainSelectionStrategy : IMenuSelectionStrategy
    {
        public string Name => "Набор массы";

        public List<Dish> SelectDishes(List<Dish> availableDishes, UserDietaryConstraints constraints)
        {
            var selected = new List<Dish>();
            double currentCalories = 0;

            foreach (MealType mealType in Enum.GetValues(typeof(MealType)))
            {
                double remainingCalories = constraints.MaxDailyCalories - currentCalories;

                var candidate = availableDishes
                    .Where(d => d.RecommendedMealType == mealType && d.GetTotalCalories() <= remainingCalories)
                    .OrderByDescending(d => d.GetTotalProteins())
                    .FirstOrDefault();

                if (candidate != null)
                {
                    selected.Add(candidate);
                    currentCalories += candidate.GetTotalCalories();
                }
            }
            return selected;
        }
    }


    //цепочка обязанностей
    public interface IDietaryHandler
    {
        void SetNextHandler(IDietaryHandler nextHandler);
        bool Handle(Dish dish, UserDietaryConstraints constraints, out string rejectReason);
    }

    public abstract class BaseDietaryHandler : IDietaryHandler
    {
        private IDietaryHandler? _nextHandler;

        public void SetNextHandler(IDietaryHandler nextHandler)
        {
            _nextHandler = nextHandler;
        }

        public virtual bool Handle(Dish dish, UserDietaryConstraints constraints, out string rejectReason)
        {
            if (_nextHandler != null)
            {
                return _nextHandler.Handle(dish, constraints, out rejectReason);
            }
            rejectReason = string.Empty;
            return true;
        }
    }

    public class AllergenCheckHandler : BaseDietaryHandler
    {
        public override bool Handle(Dish dish, UserDietaryConstraints constraints, out string rejectReason)
        {
            foreach (var item in dish.Ingredients)
            {
                if (!string.IsNullOrEmpty(item.Ingredient.AllergenTag) &&
                    constraints.ExcludedAllergens.Contains(item.Ingredient.AllergenTag, StringComparer.OrdinalIgnoreCase))
                {
                    rejectReason = $"Блюдо '{dish.Name}' содержит аллерген ({item.Ingredient.AllergenTag}).";
                    return false;
                }
            }
            return base.Handle(dish, constraints, out rejectReason);
        }
    }

    public class DietaryTagCheckHandler : BaseDietaryHandler
    {
        public override bool Handle(Dish dish, UserDietaryConstraints constraints, out string rejectReason)
        {
            if (constraints.RequiredTag.HasValue &&
                constraints.RequiredTag.Value != DietaryTag.None &&
                dish.Tag != constraints.RequiredTag.Value)
            {
                rejectReason = $"Блюдо '{dish.Name}' не соответствует диете {constraints.RequiredTag.Value}.";
                return false;
            }
            return base.Handle(dish, constraints, out rejectReason);
        }
    }

    public class CalorieLimitCheckHandler : BaseDietaryHandler
    {
        public override bool Handle(Dish dish, UserDietaryConstraints constraints, out string rejectReason)
        {
            if (dish.GetTotalCalories() > constraints.MaxDailyCalories)
            {
                rejectReason = $"Блюдо '{dish.Name}' превышает лимит калорий ({dish.GetTotalCalories():F0} ккал).";
                return false;
            }
            return base.Handle(dish, constraints, out rejectReason);
        }
    }
    //итератор
    public interface IIterator<T>
    {
        bool HasNext();
        T Next();
    }

    public class ShoppingListIterator : IIterator<ShoppingListItem>
    {
        private readonly ShoppingListItem[] _items;
        private int _position;

        public ShoppingListIterator(ShoppingListItem[] items)
        {
            _items = items;
            _position = 0;
        }

        public bool HasNext()
        {
            return _position < _items.Length;
        }

        public ShoppingListItem Next()
        {
            if (HasNext())
            {
                return _items[_position++];
            }
            throw new IndexOutOfRangeException("Достигнут конец списка покупок");
        }
    }

    public class ShoppingList
    {
        private readonly List<ShoppingListItem> _items = new();

        public void Add(ShoppingListItem item)
        {
            _items.Add(item);
        }

        public int Count => _items.Count;

        public IIterator<ShoppingListItem> GetIterator()
        {
            return new ShoppingListIterator(_items.ToArray());
        }
    }

    //прокси
    public class CachedDishRepositoryProxy : IDishRepository
    {
        private readonly IDishRepository _realRepository;
        private List<Dish>? _cachedDishes;

        public CachedDishRepositoryProxy(IDishRepository realRepository)
        {
            _realRepository = realRepository;
        }

        public Dish? GetById(int id)
        {
            return _realRepository.GetById(id);
        }

        public List<Dish> GetAll()
        {
            if (_cachedDishes == null)
            {
                _cachedDishes = _realRepository.GetAll();
            }
            return new List<Dish>(_cachedDishes);
        }


        public void Add(Dish dish)
        {
            _realRepository.Add(dish);
            _cachedDishes = null;
        }

        public void Update(Dish dish)
        {
            _realRepository.Update(dish);
            _cachedDishes = null;
        }

        public void Delete(int id)
        {
            _realRepository.Delete(id);
            _cachedDishes = null;
        }
    }
}


