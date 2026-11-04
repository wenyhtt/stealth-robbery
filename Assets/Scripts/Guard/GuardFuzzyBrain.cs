/// <summary>
/// Guard-specific Fuzzy Inference System.
/// Takes crisp sensor readings, runs fuzzy rules, returns a crisp decision.
/// </summary>
public static class GuardFuzzyBrain
{
    // ----------------------------------------------------------------
    // Public data types
    // ----------------------------------------------------------------

    public enum Behavior { Patrol, Investigate, Chase }

    /// <summary>Crisp inputs fed into the fuzzy engine each frame.</summary>
    public struct Inputs
    {
        /// <summary>How clearly the guard sees the player [0 = nothing, 1 = perfect sight].</summary>
        public float visualClarity;
        /// <summary>How loud the most recent sound was [0 = silence, 1 = deafening].</summary>
        public float soundIntensity;
        /// <summary>Guard's current alertness memory [0 = calm, 1 = full chase].</summary>
        public float currentAlertness;
    }

    /// <summary>Crisp outputs produced by defuzzification.</summary>
    public struct Decision
    {
        public float targetAlertness;   // desired alertness [0..1]
        public float targetSpeed;       // desired nav speed (m/s)
        public Behavior behavior;       // dominant behavior mode
    }

    // ----------------------------------------------------------------
    // Tuning constants (speed range)
    // ----------------------------------------------------------------

    private const float PatrolSpeed      = 2.0f;
    private const float InvestigateSpeed = 2.8f;
    private const float ChaseSpeed       = 3.8f;

    // ----------------------------------------------------------------
    // Evaluate: the entire fuzzy pipeline in one call
    // ----------------------------------------------------------------

    public static Decision Evaluate(Inputs inp)
    {
        // === Step 1: Fuzzify inputs into linguistic terms ===

        // Visual clarity sets
        float visNone = FuzzyLogic.LeftShoulder(inp.visualClarity, 0.00f, 0.15f);
        float visLow  = FuzzyLogic.Triangle(inp.visualClarity,     0.10f, 0.40f, 0.70f);
        float visHigh = FuzzyLogic.RightShoulder(inp.visualClarity,0.60f, 0.85f);

        // Sound intensity sets
        float sndNone  = FuzzyLogic.LeftShoulder(inp.soundIntensity, 0.00f, 0.15f);
        float sndFaint = FuzzyLogic.Triangle(inp.soundIntensity,     0.10f, 0.45f, 0.75f);
        float sndLoud  = FuzzyLogic.RightShoulder(inp.soundIntensity,0.65f, 0.90f);

        // Current alertness sets (memory)
        float alertCalm       = FuzzyLogic.LeftShoulder(inp.currentAlertness, 0.00f, 0.35f);
        float alertSuspicious = FuzzyLogic.Triangle(inp.currentAlertness,     0.25f, 0.55f, 0.80f);
        float alertAggressive = FuzzyLogic.RightShoulder(inp.currentAlertness,0.70f, 0.95f);

        // === Step 2: Evaluate fuzzy rules ===
        //
        // Each rule:  weight = fuzzy AND/OR of conditions
        //             outputs = constant alertness target & speed (Sugeno order-0)

        // Rule 1: Clear sight -> full chase
        float w1 = visHigh;

        // Rule 2: Glimpse + loud sound -> almost full chase
        float w2 = FuzzyLogic.And(visLow, sndLoud);

        // Rule 3: Glimpse only, no sound -> suspicious
        float w3 = FuzzyLogic.And(visLow, sndNone);

        // Rule 4: No sight + loud sound -> investigate
        float w4 = FuzzyLogic.And(visNone, sndLoud);

        // Rule 5: No sight + faint sound -> mild investigate
        float w5 = FuzzyLogic.And(visNone, sndFaint);

        // Rule 6: Nothing at all -> calm patrol
        float w6 = FuzzyLogic.And(visNone, sndNone);

        // Rule 7: Was aggressive but lost sight -> search (decaying chase)
        float w7 = FuzzyLogic.And(alertAggressive, visNone);

        // === Step 3: Defuzzify (Sugeno weighted average) ===

        float[] weights = { w1,   w2,   w3,   w4,   w5,   w6,   w7   };

        // Target alertness outputs per rule
        float[] alertOutputs = { 1.0f, 0.95f, 0.55f, 0.65f, 0.40f, 0.0f, 0.55f };
        float targetAlertness = FuzzyLogic.DefuzzifySugeno(weights, alertOutputs, 0f);

        // Target speed outputs per rule
        float[] speedOutputs = { ChaseSpeed, ChaseSpeed, InvestigateSpeed,
                                 InvestigateSpeed, InvestigateSpeed, PatrolSpeed,
                                 InvestigateSpeed };
        float targetSpeed = FuzzyLogic.DefuzzifySugeno(weights, speedOutputs, PatrolSpeed);

        // === Step 4: Pick dominant behavior from alertness ===

        Behavior behavior;
        if (targetAlertness >= 0.70f)
            behavior = Behavior.Chase;
        else if (targetAlertness >= 0.35f)
            behavior = Behavior.Investigate;
        else
            behavior = Behavior.Patrol;

        return new Decision
        {
            targetAlertness = targetAlertness,
            targetSpeed     = targetSpeed,
            behavior        = behavior
        };
    }
}
