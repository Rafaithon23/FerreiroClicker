using UnityEngine;
using UnityEngine.UI;

namespace ForgeDefense
{
    public sealed partial class ForgeDefenseView
    {
        public const string DefenseTutorialKey = "fc_defense_tutorial_v1";
        UnityEngine.UI.Button onboardingNext;
        RectTransform onboarding;
        Text onboardingTitle, onboardingBody, onboardingPage, nextPageText;
        public bool OnboardingOpen => onboarding != null && onboarding.gameObject.activeSelf;
        public int OnboardingPage { get; private set; }

        void CreateOnboarding()
        {
            onboarding = Frame(canvas.transform, "Tutorial da defesa", 0, 0, 940, 470);
            onboardingTitle = Label(onboarding, "", 0, 175, 860, 45, 26, 3, TextAnchor.MiddleCenter, pixelFont);
            onboardingPage = Label(onboarding, "", 0, 130, 860, 26, 13, 2, TextAnchor.MiddleCenter, pixelFont);
            onboardingBody = Label(onboarding, "", 0, 5, 840, 200, 19, 3, TextAnchor.MiddleCenter, textFont);
            var next = Button(onboarding, "PROXIMO", 175, -170, 300, 45, AdvanceOnboarding, true);
            next.name = "TutorialNext";
            onboardingNext = next;
            nextPageText = next.transform.parent.GetComponentInChildren<Text>();
            var skip = Button(onboarding, "PULAR", -175, -170, 300, 45, CloseOnboarding);
            skip.name = "TutorialSkip";
            Label(onboarding, "O jogo fica pausado. P2 pode entrar com START ou F2.", 0, -215, 860, 28, 15, 2, TextAnchor.MiddleCenter, textFont);
            onboarding.gameObject.SetActive(false);
            onboarding.gameObject.AddComponent<ModalNavigationScope>();
            if (session.IsLocal && ProgressPrefs.GetInt(DefenseTutorialKey, 0) == 0)
                BeginOnboarding();
        }

        public void BeginOnboarding()
        {
            OnboardingPage = 0;
            session.LocalPaused = true;
            onboarding.gameObject.SetActive(true);
            onboarding.SetAsLastSibling();
            ShowOnboardingPage();
        }

        public void AdvanceOnboarding()
        {
            if (!OnboardingOpen)
                return;
            if (++OnboardingPage >= 3)
            {
                CloseOnboarding();
                return;
            }

            ShowOnboardingPage();
        }

        void ShowOnboardingPage()
        {
            onboardingPage.text = (OnboardingPage + 1) + " / 3 - SOLO OU COOP LOCAL";
            if (OnboardingPage == 0)
            {
                onboardingTitle.text = "PROTEJA A FORJA";
                onboardingBody.text = "Elimine os inimigos e sobreviva a cinco ondas.\nA barra no topo mostra a vida da forja: se chegar a zero, acabou.\nVoc\u00ea pode jogar sozinho do in\u00edcio ao fim.\nUm amigo pode entrar na mesma m\u00e1quina, sem internet.";
            }
            else if (OnboardingPage == 1)
            {
                onboardingTitle.text = "MOVA, MARTELE E DESVIE";
                onboardingBody.text = "P1: WASD para mover; mouse para mirar; clique ou Espa\u00e7o para atacar.\nShift ou bot\u00e3o direito faz dash; aguarde a recarga.\nP2 entra com START no controle ou F2 no teclado.\nP2 no teclado: setas, Enter para atacar e Shift direito para dash.";
            }
            else
            {
                onboardingTitle.text = "JUNTOS ATE A ULTIMA ONDA";
                onboardingBody.text = "Se o parceiro cair, aproxime-se e segure E (P1),\nCtrl direito (P2 no teclado) ou X no controle para reanimar.\nSe todos cairem, ou a forja for destruida, a defesa termina.\nVencer devolve voc\u00ea ao clicker com uma recompensa.\nSair da defesa conta como derrota. ESC abre a ajuda durante a partida.";
            }

            if (UnityEngine.EventSystems.EventSystem.current != null && onboardingNext != null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(onboardingNext.gameObject);
            if (nextPageText != null)
                nextPageText.text = OnboardingPage == 2 ? "JOGAR" : "PROXIMO";
        }

        public void CloseOnboarding()
        {
            if (onboarding == null)
                return;
            onboarding.gameObject.SetActive(false);
            onboarding.gameObject.AddComponent<ModalNavigationScope>();
            session.LocalPaused = false;
            ProgressPrefs.SetInt(DefenseTutorialKey, 1);
            ProgressPrefs.Save();
        }
    }
}
