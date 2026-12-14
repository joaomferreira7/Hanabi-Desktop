using Godot;
using Blindhand.Core;

namespace Blindhand.Game;

/// <summary>Sprint 4 grey-box Table scene, built entirely in code.</summary>
public partial class GameController : Control
{
	private const int PlayerCount = 3;
	private const int HumanSeat = 0;
	private const int SidebarWidth = 320;

	private static readonly Color FeltColor = new(0.055f, 0.16f, 0.13f);
	private static readonly Color PanelColor = new(1f, 1f, 1f, 0.055f);
	private static readonly Color PanelColorActive = new(1f, 1f, 1f, 0.10f);
	private static readonly Color GoldAccent = new(0.93f, 0.76f, 0.28f);
	private static readonly Color RedAccent = new(0.85f, 0.27f, 0.27f);
	private static readonly Color BlueAccent = new(0.27f, 0.50f, 0.88f);
	private static readonly Color GreyAccent = new(0.30f, 0.33f, 0.38f);
	private static readonly Color NeutralCardColor = new(0.25f, 0.27f, 0.33f);
	private static readonly Color TextBright = new(0.95f, 0.96f, 0.98f);
	private static readonly Color TextMuted = new(0.70f, 0.74f, 0.78f);

	private static readonly string[] SuitNames = ["Red", "Yellow", "Green", "Blue", "White"];
	private static readonly Color[] SuitColors =
	[
		new(0.82f, 0.20f, 0.24f),
		new(0.92f, 0.77f, 0.22f),
		new(0.22f, 0.67f, 0.38f),
		new(0.22f, 0.48f, 0.87f),
		new(0.93f, 0.93f, 0.95f),
	];
	private static readonly Color[] SuitTextColors =
	[
		TextBright,
		new(0.16f, 0.13f, 0.03f),
		TextBright,
		TextBright,
		new(0.12f, 0.12f, 0.14f),
	];

	private GameEngine _engine = null!;
	private int? _selectedHandIndex;

	private PanelContainer _statusPanel = null!;
	private Label _statusLabel = null!;
	private HBoxContainer _statsBar = null!;

	private PanelContainer _humanPanel = null!;
	private Label _humanBadge = null!;
	private HBoxContainer _humanCardRow = null!;
	private VBoxContainer _botsContainer = null!;

	private Label _discardLabel = null!;
	private Button _playButton = null!;
	private Button _discardButton = null!;
	private Button _hintButton = null!;
	private PanelContainer _hintPanel = null!;
	private OptionButton _targetOption = null!;
	private OptionButton _typeOption = null!;
	private OptionButton _valueOption = null!;

	private RichTextLabel _eventLog = null!;
	private VBoxContainer _turnOrderList = null!;

	private Godot.Timer _botTimer = null!;
	private readonly ButtonGroup _handButtonGroup = new();

	public override void _Ready()
	{
		ulong seed = (ulong)(Time.GetUnixTimeFromSystem() * 1000);
		_engine = new GameEngine(RuleSet.Default, PlayerCount, seed);

		BuildUi();

		_botTimer = new Godot.Timer { WaitTime = 0.6, OneShot = true };
		AddChild(_botTimer);
		_botTimer.Timeout += OnBotTimerTimeout;

		Log($"[color=#eecf6b]New game.[/color] Seed {seed}. {PlayerCount} players. You are seat {HumanSeat}.");
		Render();
		MaybeStartBotTurns();
	}

	// ----- UI construction -----------------------------------------------------------

	private void BuildUi()
	{
		var background = new ColorRect { Color = FeltColor };
		background.SetAnchorsPreset(LayoutPreset.FullRect);
		AddChild(background);

		var margin = new MarginContainer();
		margin.SetAnchorsPreset(LayoutPreset.FullRect);
		foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
			margin.AddThemeConstantOverride(side, 24);
		AddChild(margin);

		var columns = new HBoxContainer();
		columns.AddThemeConstantOverride("separation", 20);
		margin.AddChild(columns);

		var leftColumn = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
		leftColumn.AddThemeConstantOverride("separation", 16);
		columns.AddChild(leftColumn);

		leftColumn.AddChild(BuildHeaderRow());
		leftColumn.AddChild(BuildStatsBar());
		leftColumn.AddChild(BuildHumanPanel());

		_botsContainer = new VBoxContainer();
		_botsContainer.AddThemeConstantOverride("separation", 10);
		leftColumn.AddChild(_botsContainer);

		_discardLabel = new Label { Text = "Discard: (empty)" };
		_discardLabel.AddThemeColorOverride("font_color", TextMuted);
		_discardLabel.AddThemeFontSizeOverride("font_size", 14);
		leftColumn.AddChild(_discardLabel);

		leftColumn.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill }); // bottom spacer

		columns.AddChild(BuildSidebar());
	}

	private Control BuildHeaderRow()
	{
		var row = new HBoxContainer();

		var title = new Label { Text = "Blindhand" };
		title.AddThemeFontSizeOverride("font_size", 32);
		title.AddThemeColorOverride("font_color", TextBright);
		row.AddChild(title);

		row.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });

		_statusPanel = new PanelContainer();
		_statusLabel = new Label();
		_statusLabel.AddThemeFontSizeOverride("font_size", 16);
		_statusPanel.AddChild(_statusLabel);
		row.AddChild(_statusPanel);

		return row;
	}

	private Control BuildStatsBar()
	{
		var panel = new PanelContainer();
		panel.AddThemeStyleboxOverride("panel", MakePanelStyle(PanelColor, null));

		_statsBar = new HBoxContainer();
		_statsBar.AddThemeConstantOverride("separation", 36);
		panel.AddChild(_statsBar);

		return panel;
	}

	private Control BuildHumanPanel()
	{
		_humanPanel = new PanelContainer();

		var column = new VBoxContainer();
		column.AddThemeConstantOverride("separation", 10);
		_humanPanel.AddChild(column);

		var header = new HBoxContainer();
		var seatLabel = new Label { Text = "You" };
		seatLabel.AddThemeFontSizeOverride("font_size", 14);
		seatLabel.AddThemeColorOverride("font_color", GoldAccent);
		header.AddChild(seatLabel);

		_humanBadge = new Label { Text = "  <- to play", Visible = false };
		_humanBadge.AddThemeFontSizeOverride("font_size", 14);
		_humanBadge.AddThemeColorOverride("font_color", GoldAccent);
		header.AddChild(_humanBadge);
		column.AddChild(header);

		_humanCardRow = new HBoxContainer();
		_humanCardRow.AddThemeConstantOverride("separation", 8);
		column.AddChild(_humanCardRow);

		column.AddChild(BuildActionBar());

		_hintPanel = new PanelContainer { Visible = false };
		_hintPanel.AddThemeStyleboxOverride("panel", MakePanelStyle(PanelColorActive, GoldAccent));
		column.AddChild(_hintPanel);
		_hintPanel.AddChild(BuildHintRow());

		return _humanPanel;
	}

	private Control BuildSidebar()
	{
		var sidebar = new VBoxContainer
		{
			CustomMinimumSize = new Vector2(SidebarWidth, 0),
			SizeFlagsVertical = SizeFlags.ExpandFill,
		};
		sidebar.AddThemeConstantOverride("separation", 16);

		var logPanel = new PanelContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
		logPanel.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0, 0, 0, 0.28f), null));
		sidebar.AddChild(logPanel);

		var logColumn = new VBoxContainer();
		logColumn.AddThemeConstantOverride("separation", 8);
		logPanel.AddChild(logColumn);

		var logTitle = new Label { Text = "LOG" };
		logTitle.AddThemeFontSizeOverride("font_size", 11);
		logTitle.AddThemeColorOverride("font_color", TextMuted);
		logColumn.AddChild(logTitle);

		_eventLog = new RichTextLabel
		{
			BbcodeEnabled = true,
			ScrollFollowing = true,
			SizeFlagsVertical = SizeFlags.ExpandFill,
			SizeFlagsHorizontal = SizeFlags.ExpandFill,
		};
		_eventLog.AddThemeColorOverride("default_color", TextMuted);
		_eventLog.AddThemeFontSizeOverride("normal_font_size", 14);
		logColumn.AddChild(_eventLog);

		var turnPanel = new PanelContainer();
		turnPanel.AddThemeStyleboxOverride("panel", MakePanelStyle(PanelColor, null));
		sidebar.AddChild(turnPanel);

		var turnColumn = new VBoxContainer();
		turnColumn.AddThemeConstantOverride("separation", 8);
		turnPanel.AddChild(turnColumn);

		var turnTitle = new Label { Text = "TURN ORDER" };
		turnTitle.AddThemeFontSizeOverride("font_size", 11);
		turnTitle.AddThemeColorOverride("font_color", TextMuted);
		turnColumn.AddChild(turnTitle);

		_turnOrderList = new VBoxContainer();
		_turnOrderList.AddThemeConstantOverride("separation", 6);
		turnColumn.AddChild(_turnOrderList);

		return sidebar;
	}

	private static Control BuildStatColumn(string caption, Control content)
	{
		var column = new VBoxContainer();
		column.AddThemeConstantOverride("separation", 6);

		var label = new Label { Text = caption.ToUpperInvariant() };
		label.AddThemeFontSizeOverride("font_size", 11);
		label.AddThemeColorOverride("font_color", TextMuted);
		column.AddChild(label);
		column.AddChild(content);

		return column;
	}

	private static Control BuildDotRow(int total, int filled, Color filledColor)
	{
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 5);
		for (int i = 0; i < total; i++)
		{
			var dot = new Panel { CustomMinimumSize = new Vector2(15, 15) };
			var style = new StyleBoxFlat { BgColor = i < filled ? filledColor : new Color(1, 1, 1, 0.12f) };
			style.SetCornerRadiusAll(8);
			dot.AddThemeStyleboxOverride("panel", style);
			row.AddChild(dot);
		}
		return row;
	}

	private Control BuildActionBar()
	{
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 10);

		_playButton = new Button { Text = "Play" };
		StyleButton(_playButton, BlueAccent);
		_playButton.Pressed += OnPlayPressed;
		row.AddChild(_playButton);

		_discardButton = new Button { Text = "Discard" };
		StyleButton(_discardButton, GreyAccent);
		_discardButton.Pressed += OnDiscardPressed;
		row.AddChild(_discardButton);

		_hintButton = new Button { Text = "Give hint" };
		StyleButton(_hintButton, GoldAccent);
		_hintButton.Pressed += OnHintButtonPressed;
		row.AddChild(_hintButton);

		return row;
	}

	private Control BuildHintRow()
	{
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 10);

		row.AddChild(LabeledOption("Target", out _targetOption));
		row.AddChild(LabeledOption("Type", out _typeOption));
		_typeOption.AddItem("Suit", (int)HintType.Suit);
		_typeOption.AddItem("Rank", (int)HintType.Rank);
		_typeOption.ItemSelected += _ => RefreshHintValueOptions();

		row.AddChild(LabeledOption("Value", out _valueOption));

		var confirmButton = new Button { Text = "Confirm" };
		StyleButton(confirmButton, BlueAccent);
		confirmButton.Pressed += OnConfirmHintPressed;
		row.AddChild(confirmButton);

		var cancelButton = new Button { Text = "Cancel" };
		StyleButton(cancelButton, GreyAccent);
		cancelButton.Pressed += () => SetHintPickerOpen(false);
		row.AddChild(cancelButton);

		return row;
	}

	private static Control LabeledOption(string caption, out OptionButton option)
	{
		var column = new VBoxContainer();
		var label = new Label { Text = caption };
		label.AddThemeFontSizeOverride("font_size", 11);
		label.AddThemeColorOverride("font_color", TextMuted);
		column.AddChild(label);

		option = new OptionButton { CustomMinimumSize = new Vector2(100, 36) };
		column.AddChild(option);
		return column;
	}

	// ----- Styling helpers -------------------------------------------------------------

	private static StyleBoxFlat MakePanelStyle(Color bg, Color? borderColor)
	{
		var style = new StyleBoxFlat { BgColor = bg };
		style.SetCornerRadiusAll(10);
		style.SetBorderWidthAll(borderColor is null ? 0 : 2);
		style.BorderColor = borderColor ?? new Color(0, 0, 0, 0);
		style.ContentMarginLeft = 16;
		style.ContentMarginRight = 16;
		style.ContentMarginTop = 12;
		style.ContentMarginBottom = 12;
		return style;
	}

	private static StyleBoxFlat MakeCardStyle(Color bg, bool selected, bool hover = false)
	{
		var style = new StyleBoxFlat { BgColor = hover ? bg.Lightened(0.1f) : bg };
		style.SetCornerRadiusAll(10);
		style.SetBorderWidthAll(selected ? 3 : 1);
		style.BorderColor = selected ? GoldAccent : new Color(0, 0, 0, 0.3f);
		style.ShadowColor = new Color(0, 0, 0, 0.35f);
		style.ShadowSize = 3;
		return style;
	}

	private static void StyleButton(Button b, Color accent)
	{
		var normal = new StyleBoxFlat { BgColor = accent };
		normal.SetCornerRadiusAll(8);
		var hover = new StyleBoxFlat { BgColor = accent.Lightened(0.12f) };
		hover.SetCornerRadiusAll(8);
		var pressed = new StyleBoxFlat { BgColor = accent.Darkened(0.12f) };
		pressed.SetCornerRadiusAll(8);
		var disabled = new StyleBoxFlat { BgColor = new Color(0.22f, 0.24f, 0.28f) };
		disabled.SetCornerRadiusAll(8);

		b.AddThemeStyleboxOverride("normal", normal);
		b.AddThemeStyleboxOverride("hover", hover);
		b.AddThemeStyleboxOverride("pressed", pressed);
		b.AddThemeStyleboxOverride("disabled", disabled);
		b.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
		b.AddThemeColorOverride("font_color", TextBright);
		b.AddThemeColorOverride("font_hover_color", TextBright);
		b.AddThemeColorOverride("font_pressed_color", TextBright);
		b.AddThemeColorOverride("font_disabled_color", TextMuted);
		b.AddThemeFontSizeOverride("font_size", 16);
		b.CustomMinimumSize = new Vector2(120, 42);
		b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		b.FocusMode = FocusModeEnum.None;
	}

	// ----- Rendering ---------------------------------------------------------------------

	private void Render()
	{
		var state = _engine.State;
		var view = _engine.ViewFor(HumanSeat);
		bool humanTurn = state.Status == GameStatus.InProgress && state.ActiveSeat == HumanSeat;

		RenderStatus(state, humanTurn);
		RenderStatsBar(state);
		RenderHumanHand(view, state, humanTurn);
		RenderBotHands(view, state);
		RenderTurnOrder(state);

		_discardLabel.Text = "Discard: " + (state.DiscardPile.Count == 0
			? "(empty)"
			: string.Join(", ", state.DiscardPile.Select(c => $"{SuitNames[c.Suit]} {c.Rank}")));

		_playButton.Disabled = !humanTurn || _selectedHandIndex is null;
		_discardButton.Disabled = !humanTurn || _selectedHandIndex is null || state.HintTokens >= _engine.Rules.MaxHintTokens;
		_hintButton.Disabled = !humanTurn || state.HintTokens <= 0;
	}

	private void RenderStatus(GameState state, bool humanTurn)
	{
		Color pillColor;
		string text;

		if (state.Status == GameStatus.Ended)
		{
			pillColor = state.EndReason == GameEndReason.StrikesExhausted ? RedAccent : GoldAccent;
			text = $"GAME OVER - {state.EndReason} - Score {state.Score}/{_engine.Rules.MaxScore}";
		}
		else if (humanTurn)
		{
			pillColor = BlueAccent;
			text = "Your turn";
		}
		else
		{
			pillColor = GreyAccent;
			text = $"Seat {state.ActiveSeat} is thinking...";
		}

		_statusPanel.AddThemeStyleboxOverride("panel", MakePanelStyle(pillColor, null));
		_statusLabel.Text = text;
		_statusLabel.AddThemeColorOverride("font_color", TextBright);
	}

	private void RenderStatsBar(GameState state)
	{
		foreach (var child in _statsBar.GetChildren())
			child.QueueFree();

		_statsBar.AddChild(BuildStatColumn("Hints", BuildDotRow(_engine.Rules.MaxHintTokens, state.HintTokens, GoldAccent)));
		_statsBar.AddChild(BuildStatColumn("Strikes", BuildDotRow(_engine.Rules.MaxStrikes, state.Strikes, RedAccent)));

		var deckLabel = new Label { Text = state.DrawPile.Count.ToString() };
		deckLabel.AddThemeFontSizeOverride("font_size", 20);
		deckLabel.AddThemeColorOverride("font_color", TextBright);
		_statsBar.AddChild(BuildStatColumn("Deck", deckLabel));

		var scoreLabel = new Label { Text = $"{state.Score}/{_engine.Rules.MaxScore}" };
		scoreLabel.AddThemeFontSizeOverride("font_size", 20);
		scoreLabel.AddThemeColorOverride("font_color", TextBright);
		_statsBar.AddChild(BuildStatColumn("Score", scoreLabel));

		var stacksRow = new HBoxContainer();
		stacksRow.AddThemeConstantOverride("separation", 6);
		for (int s = 0; s < _engine.Rules.Suits; s++)
		{
			var chip = new Panel { CustomMinimumSize = new Vector2(42, 42) };
			chip.AddThemeStyleboxOverride("panel", MakeCardStyle(SuitColors[s], false));
			var label = new Label
			{
				Text = state.Stacks[s] == 0 ? "-" : state.Stacks[s].ToString(),
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center,
			};
			label.SetAnchorsPreset(LayoutPreset.FullRect);
			label.AddThemeColorOverride("font_color", SuitTextColors[s]);
			label.AddThemeFontSizeOverride("font_size", 18);
			chip.AddChild(label);
			stacksRow.AddChild(chip);
		}
		_statsBar.AddChild(BuildStatColumn("Stacks", stacksRow));
	}

	private void RenderHumanHand(PlayerView view, GameState state, bool humanTurn)
	{
		bool isActive = state.Status == GameStatus.InProgress && state.ActiveSeat == HumanSeat;
		_humanPanel.AddThemeStyleboxOverride("panel", MakePanelStyle(isActive ? PanelColorActive : PanelColor, isActive ? GoldAccent : null));
		_humanBadge.Visible = isActive;

		foreach (var child in _humanCardRow.GetChildren())
			child.QueueFree();

		var hand = view.Hands[HumanSeat];
		for (int i = 0; i < hand.Count; i++)
		{
			var (bg, fg, text) = ResolveCardVisual(hand[i]);
			int index = i;

			var button = new Button
			{
				CustomMinimumSize = new Vector2(72, 100),
				Text = text,
				ToggleMode = true,
				ButtonGroup = _handButtonGroup,
				ButtonPressed = _selectedHandIndex == i,
				FocusMode = FocusModeEnum.None,
			};
			button.AddThemeStyleboxOverride("normal", MakeCardStyle(bg, false));
			button.AddThemeStyleboxOverride("hover", MakeCardStyle(bg, false, hover: true));
			button.AddThemeStyleboxOverride("pressed", MakeCardStyle(bg, true));
			button.AddThemeStyleboxOverride("hover_pressed", MakeCardStyle(bg, true));
			button.AddThemeColorOverride("font_color", fg);
			button.AddThemeColorOverride("font_hover_color", fg);
			button.AddThemeColorOverride("font_pressed_color", fg);
			button.AddThemeFontSizeOverride("font_size", 26);
			button.Toggled += pressed => OnHandCardToggled(index, pressed);
			_humanCardRow.AddChild(button);
		}
	}

	private void RenderBotHands(PlayerView view, GameState state)
	{
		foreach (var child in _botsContainer.GetChildren())
			child.QueueFree();

		for (int seat = 0; seat < view.PlayerCount; seat++)
		{
			if (seat == HumanSeat) continue;
			bool isActive = state.Status == GameStatus.InProgress && state.ActiveSeat == seat;

			var panel = new PanelContainer();
			panel.AddThemeStyleboxOverride("panel", MakePanelStyle(isActive ? PanelColorActive : PanelColor, isActive ? GoldAccent : null));

			var seatColumn = new VBoxContainer();
			seatColumn.AddThemeConstantOverride("separation", 8);
			panel.AddChild(seatColumn);

			var header = new HBoxContainer();
			var seatLabel = new Label { Text = $"Bot - seat {seat}" };
			seatLabel.AddThemeFontSizeOverride("font_size", 14);
			seatLabel.AddThemeColorOverride("font_color", isActive ? GoldAccent : TextMuted);
			header.AddChild(seatLabel);
			if (isActive)
			{
				var badge = new Label { Text = "  <- to play" };
				badge.AddThemeFontSizeOverride("font_size", 14);
				badge.AddThemeColorOverride("font_color", GoldAccent);
				header.AddChild(badge);
			}
			seatColumn.AddChild(header);

			var cardRow = new HBoxContainer();
			cardRow.AddThemeConstantOverride("separation", 8);

			var hand = view.Hands[seat];
			for (int i = 0; i < hand.Count; i++)
			{
				var (bg, fg, text) = ResolveCardVisual(hand[i]);

				var panelCard = new Panel { CustomMinimumSize = new Vector2(72, 100) };
				panelCard.AddThemeStyleboxOverride("panel", MakeCardStyle(bg, false));
				var label = new Label
				{
					Text = text,
					HorizontalAlignment = HorizontalAlignment.Center,
					VerticalAlignment = VerticalAlignment.Center,
				};
				label.SetAnchorsPreset(LayoutPreset.FullRect);
				label.AddThemeColorOverride("font_color", fg);
				label.AddThemeFontSizeOverride("font_size", 26);
				panelCard.AddChild(label);
				cardRow.AddChild(panelCard);
			}

			seatColumn.AddChild(cardRow);
			_botsContainer.AddChild(panel);
		}
	}

	private void RenderTurnOrder(GameState state)
	{
		foreach (var child in _turnOrderList.GetChildren())
			child.QueueFree();

		for (int step = 0; step < state.PlayerCount; step++)
		{
			int seat = (state.ActiveSeat + step) % state.PlayerCount;
			bool isNow = step == 0 && state.Status == GameStatus.InProgress;

			var row = new HBoxContainer();
			row.AddThemeConstantOverride("separation", 8);

			var dot = new Panel { CustomMinimumSize = new Vector2(10, 10) };
			var dotStyle = new StyleBoxFlat { BgColor = isNow ? GoldAccent : new Color(1, 1, 1, 0.18f) };
			dotStyle.SetCornerRadiusAll(5);
			dot.AddThemeStyleboxOverride("panel", dotStyle);
			row.AddChild(dot);

			string name = seat == HumanSeat ? "You" : $"Bot - seat {seat}";
			var label = new Label { Text = isNow ? $"{name} (now)" : name };
			label.AddThemeFontSizeOverride("font_size", 13);
			label.AddThemeColorOverride("font_color", isNow ? GoldAccent : TextMuted);
			row.AddChild(label);

			_turnOrderList.AddChild(row);
		}
	}

	private (Color Bg, Color Fg, string Text) ResolveCardVisual(PlayerViewSlot slot)
	{
		if (slot.Card is { } c)
			return (SuitColors[c.Suit], SuitTextColors[c.Suit], c.Rank.ToString());

		bool suitKnown = slot.Knowledge.IsSuitKnown;
		bool rankKnown = slot.Knowledge.IsRankKnown;

		if (suitKnown && rankKnown)
		{
			int suit = IndexOfTrue(slot.Knowledge.PossibleSuits);
			int rank = IndexOfTrue(slot.Knowledge.PossibleRanks) + 1;
			return (SuitColors[suit], SuitTextColors[suit], rank.ToString());
		}
		if (suitKnown)
		{
			int suit = IndexOfTrue(slot.Knowledge.PossibleSuits);
			return (SuitColors[suit].Darkened(0.4f), TextMuted, "?");
		}
		if (rankKnown)
		{
			int rank = IndexOfTrue(slot.Knowledge.PossibleRanks) + 1;
			return (NeutralCardColor, TextBright, rank.ToString());
		}
		return (NeutralCardColor, TextMuted, "?");
	}

	private static int IndexOfTrue(IReadOnlyList<bool> values)
	{
		for (int i = 0; i < values.Count; i++)
			if (values[i]) return i;
		return -1;
	}

	// ----- Interaction ---------------------------------------------------------------------

	private void OnHandCardToggled(int index, bool pressed)
	{
		if (pressed) _selectedHandIndex = index;
		Render();
	}

	private void OnPlayPressed()
	{
		if (_selectedHandIndex is { } idx) SubmitHumanAction(new PlayAction(HumanSeat, idx));
	}

	private void OnDiscardPressed()
	{
		if (_selectedHandIndex is { } idx) SubmitHumanAction(new DiscardAction(HumanSeat, idx));
	}

	private void OnHintButtonPressed() => SetHintPickerOpen(true);

	private void SetHintPickerOpen(bool open)
	{
		_hintPanel.Visible = open;
		if (!open) return;

		_targetOption.Clear();
		for (int s = 0; s < _engine.State.PlayerCount; s++)
		{
			if (s == HumanSeat) continue;
			_targetOption.AddItem($"Seat {s}", s);
		}
		RefreshHintValueOptions();
	}

	private void RefreshHintValueOptions()
	{
		_valueOption.Clear();
		bool suitMode = _typeOption.GetSelectedId() == (int)HintType.Suit;
		if (suitMode)
		{
			for (int s = 0; s < SuitNames.Length; s++)
				_valueOption.AddItem(SuitNames[s], s);
		}
		else
		{
			for (int r = 1; r <= _engine.Rules.MaxRank; r++)
				_valueOption.AddItem(r.ToString(), r);
		}
	}

	private void OnConfirmHintPressed()
	{
		if (_targetOption.ItemCount == 0 || _valueOption.ItemCount == 0) return;

		int target = _targetOption.GetSelectedId();
		var type = (HintType)_typeOption.GetSelectedId();
		int value = _valueOption.GetSelectedId();

		SetHintPickerOpen(false);
		SubmitHumanAction(new HintAction(HumanSeat, target, type, value));
	}

	private void SubmitHumanAction(IGameAction action)
	{
		var validation = _engine.Validate(action);
		if (!validation.IsValid)
		{
			Log($"[color=#e07a7a][Rejected][/color] {validation.Reason}");
			return;
		}

		ApplyAndLog(action);
		_selectedHandIndex = null;
		Render();
		MaybeStartBotTurns();
	}

	private void MaybeStartBotTurns()
	{
		if (_engine.State.Status == GameStatus.InProgress && _engine.State.ActiveSeat != HumanSeat)
			_botTimer.Start();
	}

	private void OnBotTimerTimeout()
	{
		if (_engine.State.Status != GameStatus.InProgress || _engine.State.ActiveSeat == HumanSeat)
		{
			Render();
			return;
		}

		var action = PlaceholderBot.ChooseAction(_engine, _engine.State.ActiveSeat);
		ApplyAndLog(action);
		Render();
		MaybeStartBotTurns();
	}

	private void ApplyAndLog(IGameAction action)
	{
		foreach (var e in _engine.Apply(action))
		{
			string? line = DescribeEvent(e);
			if (line is not null) Log(line);
		}
	}

	private string? DescribeEvent(GameEvent e) => e switch
	{
		CardPlayed { Success: true } p => $"[color=#7fd99a][Play][/color] Seat {p.Seat} played {SuitNames[p.Card.Suit]} {p.Card.Rank} - success.",
		CardPlayed { Success: false } p => $"[color=#e07a7a][Miss][/color] Seat {p.Seat} played {SuitNames[p.Card.Suit]} {p.Card.Rank} - STRIKE.",
		HintGiven h => $"[color=#8fb6e0][Hint][/color] Seat {h.GiverSeat} -> seat {h.TargetSeat}: {(h.Type == HintType.Suit ? SuitNames[h.Value] : "rank " + h.Value)} ({h.AffectedHandIndices.Count} card(s)).",
		CardDiscarded d => $"[Discard] Seat {d.Seat} discarded {SuitNames[d.Card.Suit]} {d.Card.Rank}.",
		SuitCompleted s => $"[color=#eecf6b]*** {SuitNames[s.Suit]} suit completed! ***[/color]",
		FinalRoundStarted f => $"[color=#eecf6b]Deck is empty - {f.TurnsRemaining} turn(s) left.[/color]",
		GameEnded g => $"[color=#eecf6b][b]GAME OVER: {g.Reason}, score {g.Score}/{_engine.Rules.MaxScore}.[/b][/color]",
		_ => null,
	};

	private void Log(string bbcodeText) => _eventLog.AppendText(bbcodeText + "\n");
}
