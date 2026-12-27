using System;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace CopyMaster
{
    public sealed class ClipCard : Border
    {
        public Action InvokeAction;

        public void Invoke()
        {
            Action action = InvokeAction;
            if (action != null) action();
        }

        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new ClipCardPeer(this);
        }

        private sealed class ClipCardPeer : FrameworkElementAutomationPeer, IInvokeProvider
        {
            private readonly ClipCard _card;

            public ClipCardPeer(ClipCard owner) : base(owner)
            {
                _card = owner;
            }

            protected override string GetClassNameCore()
            {
                return "ClipCard";
            }

            protected override AutomationControlType GetAutomationControlTypeCore()
            {
                return AutomationControlType.Button;
            }

            public override object GetPattern(PatternInterface patternInterface)
            {
                if (patternInterface == PatternInterface.Invoke) return this;
                return base.GetPattern(patternInterface);
            }

            public void Invoke()
            {
                _card.Invoke();
            }
        }
    }
}
