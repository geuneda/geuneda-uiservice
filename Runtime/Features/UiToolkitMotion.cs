using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

// ReSharper disable CheckNamespace

namespace Geuneda.UiService
{
	public static class UiToolkitMotion
	{
		public const string LoopClass = "geuneda-loop";
		public const string LoopTurnClass = "geuneda-loop--turn";
		public const string LoopOnClass = "geuneda-loop--on";
		public const string LoopResetClass = "geuneda-loop--reset";
		public const string PulseOnClass = "geuneda-pulse--on";

		private const string LoopBoundClass = "geuneda-loop--bound";
		private const long IdleMs = 250;

		private static readonly Action<VisualElement> StartLoop = Start;

		public static void BindLoops(VisualElement root)
		{
			root.Query<VisualElement>(className: LoopClass).ForEach(StartLoop);
		}

		public static void Pulse(VisualElement element)
		{
			long leg = DurationMs(element);
			if (leg <= 0 || element.ClassListContains(PulseOnClass))
			{
				return;
			}

			element.AddToClassList(PulseOnClass);
			element.schedule.Execute(() => element.RemoveFromClassList(PulseOnClass)).StartingIn(leg);
		}

		public static long DurationMs(VisualElement element)
		{
			IEnumerable<TimeValue> durations = element.resolvedStyle.transitionDuration;
			if (durations is IReadOnlyList<TimeValue> list)
			{
				return list.Count > 0 ? Ms(list[0]) : 0;
			}

			foreach (TimeValue time in durations)
			{
				return Ms(time);
			}

			return 0;
		}

		private static long Ms(TimeValue time)
		{
			return (long)(time.unit == TimeUnit.Second ? time.value * 1000f : time.value);
		}

		private static void Start(VisualElement element)
		{
			if (element.ClassListContains(LoopBoundClass))
			{
				return;
			}

			element.AddToClassList(LoopBoundClass);
			element.schedule.Execute(new Runner(element).Tick).Every(0);
		}

		private sealed class Runner
		{
			private readonly VisualElement _element;
			private readonly bool _turn;
			private long _wakeAt;
			private long _leg;

			public Runner(VisualElement element)
			{
				_element = element;
				_turn = element.ClassListContains(LoopTurnClass);
			}

			public void Tick(TimerState time)
			{
				if (time.now < _wakeAt)
				{
					return;
				}

				bool on = _element.ClassListContains(LoopOnClass);
				if (!_element.ClassListContains(LoopResetClass))
				{
					IResolvedStyle style = _element.resolvedStyle;
					bool shown = style.display == DisplayStyle.Flex && style.visibility == Visibility.Visible;
					_leg = shown ? DurationMs(_element) : 0;
				}

				if (_leg <= 0)
				{
					_element.RemoveFromClassList(LoopOnClass);
					_element.RemoveFromClassList(LoopResetClass);
					_wakeAt = time.now + IdleMs;
					return;
				}

				bool rewind = _turn && on;
				_element.EnableInClassList(LoopResetClass, rewind);
				_element.EnableInClassList(LoopOnClass, !on);
				_wakeAt = rewind ? time.now : time.now + _leg;
			}
		}
	}
}
