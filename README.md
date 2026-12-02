# 🍳 Recipe Manager

A modern, elegant desktop application built with **C# (.NET 8 WPF)** and **SQLite**, designed to simplify meal discovery, cooking, weekly meal planning, and automated grocery shopping.

---

## 🌟 Key Features

### 1. 🏠 Home Dashboard
* **Chef's Featured Recipe**: Eye-catching hero banner highlighting top dishes with quick-action buttons.
* **Quick Access Bar**: One-click shortcuts to *Browse Recipes*, *Add New Recipe*, *Meal Planner*, *Shopping List*, and *Favorite Recipes*.
* **Today's Planned Meals**: Dedicated real-time overview displaying today's scheduled meals (Breakfast, Lunch, Evening Snacks, Dinner) along with estimated cooking times.
* **Interactive Category Pills**: Instant filtering for *Breakfast*, *Lunch*, *Dinner*, *Snacks*, *Desserts*, *Vegetarian*, and *Non-Vegetarian*.
* **Featured & Recent Recipes**: Curated recipe cards with high-definition visuals, prep/cook times, and difficulty badges.

### 2. 📖 Recipe Library & AI Chef Model Generation
* **Multi-Cuisine Collection**: Pre-seeded with 10 authentic recipes across diverse cuisines.
* **✨ AI Model Dynamic Recipe Generation (Any Food Search)**:
  * When you search for **any food or dish** (e.g., *Pizza*, *Tacos*, *Sushi*, *Ramen*, *Apple Pie*, *Samosa*, *Guacamole*, *Pad Thai*, etc.), if it is not already in your library, the **AI Chef Model automatically creates a complete gourmet recipe**!
  * Complete with dish description, realistic preparation & cooking times, difficulty, cuisine, complete ingredients table with units, step-by-step instructions, chef tips, food photo, and a YouTube cooking tutorial link.
  * The newly generated recipe is **automatically saved into your local SQLite database**, permanently expanding your cookbook!
  * **Dual Engine Support**:
    1. **Built-in Culinary Knowledge Engine**: Fast, comprehensive, and works 100% offline without needing any API key.
    2. **Google Gemini LLM Integration**: Set your `GEMINI_API_KEY` environment variable to unlock Google DeepMind's Gemini 1.5 Flash model for AI-crafted chef recipes.
* **Smart Search & Multi-Criteria Filtering**:
  * Real-time search across recipe names, descriptions, cuisines, and ingredients.
  * Filter by **Category**, **Cuisine**, **Difficulty** (Easy / Medium / Hard), **Dietary Preference** (Vegetarian, Vegan, Gluten-Free, Non-Vegetarian), and **Max Cooking Time Slider**.
  * Sort by Name (A-Z, Z-A), Cooking Time (Quickest / Longest), Servings, and Recently Added.

### 3. 🔍 Recipe Details & Dynamic Servings Adjustment
* **Dynamic Servings Recalculator**: Automatically scales ingredient quantities proportionally when adjusting servings (e.g., scaling 2 servings of 200g rice to 4 servings updates it to 400g).
* **Step-by-Step Cooking Guide**: Sequential numbered steps with clear instructions.
* **Chef's Secret Tips**: Curated cooking tips for each dish.
* **Integrated YouTube Video Player**: Direct browser playback with YouTube thumbnail previews and URL validation.
* **Instant Meal Planning**: Add the recipe directly to any date and meal slot in the calendar.
* **Instant Grocery Export**: Send all recipe ingredients (at the current serving scale) straight to the shopping list with one click.
* **Edit & Delete Protection**: Update custom recipes anytime or delete with safe confirmation dialogs.

### 4. ➕ Add and Manage Custom Recipes
* Create and edit custom recipes stored permanently in the SQLite database.
* **Dynamic Ingredients Table**: Add, remove, and adjust ingredients with Name, Quantity, Unit, and Category.
* **Dynamic Cooking Steps**: Add, delete, and reorder cooking steps (Move Up / Move Down).
* **Dietary Flags & Image Uploads**: Local file picker for images or web image URLs.
* **Input Validation**: Verifies mandatory fields, positive cook times, valid YouTube URLs, and at least one ingredient and step.

### 5. 📅 Weekly Meal Planner
* **7-Day Grid View**: Organized into Monday through Sunday with week navigation (`◀ Previous Week`, `Today`, `Next Week ▶`).
* **4 Meal Slots per Day**: *Breakfast*, *Lunch*, *Evening Snacks*, and *Dinner*.
* **Slot Management**: Add recipes to specific slots via a visual recipe selector modal, or remove planned meals.
* **Daily Time Estimation**: Calculates total estimated cooking time for each day.
* **Auto-Generate Weekly Shopping List**: Compiles ingredients for all planned meals in the week into the shopping list.

### 6. 🛒 Automatic Shopping List Generator & Unit Combiner
* **Unit Compatibility Engine**:
  * Merges identical ingredients when units belong to compatible families:
    * Weight: `g` and `kg` (converts grams to kg if $\ge 1000\text{g}$).
    * Volume: `ml` and `l` (converts ml to litres if $\ge 1000\text{ml}$).
    * Counts: `pieces`, `pcs`.
    * Spoons: `tbsp`, `tsp`.
  * Preserves incompatible units safely as distinct items without erroneous arithmetic.
* **Category Organization**: Groups groceries into *Vegetables*, *Fruits*, *Dairy*, *Meat*, *Grains*, *Spices*, and *Other*.
* **Interactive Checkboxes**: Toggle purchased items with strikethrough styling and muted opacity.
* **Manual Add & Edit**: Quickly add grocery items with custom quantities and units.
* **Export & Copy**:
  * Export the entire shopping list to a formatted `.txt` file.
  * Copy formatted list directly to the Windows clipboard.
  * Clear purchased items in bulk with confirmation.

### 7. ❤️ Favorites
* Bookmark beloved recipes with the heart icon.
* Dedicated Favorites view with quick search and one-click removal.

---

## 🛠️ Technology Stack & Architecture

* **Framework**: .NET 8 WPF (Windows Presentation Foundation)
* **Language**: C# 12
* **Architecture**: MVVM (Model-View-ViewModel) with separation of concerns:
  * `Models/`: Domain entities and enumerations.
  * `Data/`: SQLite DDL schema creation and automatic seed data runner.
  * `Services/`: Business logic, database operations, YouTube URL parsing, dialogs, and navigation.
  * `ViewModels/`: Presentation logic, `RelayCommand`, `AsyncRelayCommand`, dynamic property notifications.
  * `Views/`: Modern XAML views with custom user controls and dialogs.
  * `Styles/`: Food-inspired warm color palette, card drop shadows, and razor-sharp vector SVG icons.
* **Database**: SQLite with `Microsoft.Data.Sqlite` (8.0.10).

---

## 📂 Project Structure

```text
RecipeManager/
├── RecipeManager.sln                     # Visual Studio Solution File
├── RecipeManager.csproj                  # .NET 8 WPF Project File
├── App.xaml / App.xaml.cs                # Application Startup & DI Container
├── MainWindow.xaml / .cs                 # Main Shell with Sidebar & Navigation
│
├── Models/
│   ├── Enums.cs                          # DifficultyLevel, MealType, IngredientCategory
│   ├── Ingredient.cs                     # Base Ingredient Entity
│   ├── RecipeIngredient.cs               # Recipe-Ingredient relationship & servings scaling
│   ├── CookingStep.cs                    # Numbered instruction steps
│   ├── Recipe.cs                         # Complete Recipe entity with metadata
│   ├── MealPlan.cs                       # Meal planner slot entry
│   ├── ShoppingList.cs                   # Shopping list container
│   └── ShoppingListItem.cs               # Individual grocery items
│
├── Data/
│   └── DatabaseContext.cs                # SQLite connection, DDL tables & 10 sample recipes
│
├── Services/
│   ├── IDatabaseService.cs               # Low-level connection management
│   ├── IRecipeService.cs                 # Recipe CRUD, multi-criteria filtering, & favorites
│   ├── IMealPlannerService.cs            # Weekly meal plan scheduling & day summaries
│   ├── IShoppingListService.cs           # Grocery management, unit combiner & text exporter
│   ├── IYouTubeService.cs                # URL validation, thumbnail extraction & browser playback
│   ├── INavigationService.cs             # MVVM view model navigator
│   └── IDialogService.cs                 # Confirmation, meal plan picker & file dialogs
│
├── ViewModels/
│   ├── ViewModelBase.cs                  # INotifyPropertyChanged & busy state base
│   ├── RelayCommand.cs                   # Synchronous & Asynchronous ICommand implementations
│   ├── MainViewModel.cs                  # Shell navigation, global search & live stats
│   ├── HomeViewModel.cs                  # Dashboard hero, categories, today's meals
│   ├── RecipeLibraryViewModel.cs         # Library browsing, filtering, search & sorting
│   ├── RecipeDetailsViewModel.cs         # Servings recalculation, video, planner & list exports
│   ├── AddEditRecipeViewModel.cs         # Dynamic ingredient rows, steps & recipe form
│   ├── MealPlannerViewModel.cs           # 7-day grid, meal slot picker & week navigation
│   ├── ShoppingListViewModel.cs          # Categorized grocery items & unit combination
│   └── FavoritesViewModel.cs             # Bookmarked recipes collection
│
├── Views/
│   ├── HomeView.xaml / .cs
│   ├── RecipeLibraryView.xaml / .cs
│   ├── RecipeDetailsView.xaml / .cs
│   ├── AddEditRecipeView.xaml / .cs
│   ├── MealPlannerView.xaml / .cs
│   ├── ShoppingListView.xaml / .cs
│   ├── FavoritesView.xaml / .cs
│   └── Dialogs/
│       ├── AddToMealPlanDialog.xaml / .cs
│       └── SelectRecipeForSlotDialog.xaml / .cs
│
├── Converters/
│   └── ValueConverters.cs                # WPF value converters (Boolean, Null, Equality, Colors)
│
└── Styles/
    ├── Colors.xaml                       # Warm cream, orange, and sage color palette
    └── Styles.xaml                       # Modern card drop shadows, rounded controls & SVG icons
```

---

## 🗄️ Database Design (SQLite)

The SQLite database is automatically created in `%LOCALAPPDATA%\RecipeManager\recipemanager.db`:

* **`Recipes`**: `RecipeId`, `RecipeName`, `Description`, `ImagePath`, `Cuisine`, `Category`, `PreparationTime`, `CookingTime`, `Servings`, `Difficulty`, `YouTubeUrl`, `IsFavorite`, `DietaryTags`, `CookingTips`, `CreatedAt`.
* **`Ingredients`**: `IngredientId`, `IngredientName`, `DefaultUnit`, `IngredientCategory`.
* **`RecipeIngredients`**: `RecipeIngredientId`, `RecipeId`, `IngredientId`, `Quantity`, `Unit`. (Foreign keys with cascade delete).
* **`CookingSteps`**: `StepId`, `RecipeId`, `StepNumber`, `Instruction`. (Foreign keys with cascade delete).
* **`MealPlans`**: `MealPlanId`, `RecipeId`, `PlannedDate`, `MealType`, `PlannedServings`.
* **`ShoppingLists`**: `ShoppingListId`, `ListName`, `CreatedAt`.
* **`ShoppingListItems`**: `ShoppingListItemId`, `ShoppingListId`, `IngredientName`, `Quantity`, `Unit`, `Category`, `IsPurchased`.

---

## 🚀 How to Build and Run

### Prerequisites
* Windows 10 or Windows 11
* [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or higher
* [Visual Studio 2022](https://visualstudio.microsoft.com/vs/) (with **.NET Desktop Development** workload) or Visual Studio Code with the C# Dev Kit extension.

### Option 1: Running in Visual Studio 2022
1. Open Visual Studio 2022.
2. Click **Open a project or solution**.
3. Select `RecipeManager.sln` from the project folder (`e:\hi\RecipeManager.sln`).
4. Ensure the build configuration is set to **Debug** or **Release** and **Any CPU**.
5. Press **F5** or click the green **▶ Start** button.
6. The application will build, initialize the SQLite database with 10 sample recipes, and launch the Home Dashboard.

### Option 2: Running via Command Line / Terminal
1. Open PowerShell or Command Prompt.
2. Navigate to the project directory:
   ```powershell
   cd e:\hi
   ```
3. Restore NuGet packages and build:
   ```powershell
   dotnet build
   ```
4. Run the application:
   ```powershell
   dotnet run
   ```

---

## 🎥 YouTube Cooking Video Integration

* When entering a YouTube URL in a recipe, the application validates standard YouTube formats:
  * `https://www.youtube.com/watch?v=VIDEO_ID`
  * `https://youtu.be/VIDEO_ID`
  * `https://www.youtube.com/shorts/VIDEO_ID`
* Automatic extraction of high-resolution thumbnails (`https://img.youtube.com/vi/{id}/hqdefault.jpg`).
* Clicking **Watch Video** safely launches the video in the user's default web browser according to official YouTube API and playback guidelines.
