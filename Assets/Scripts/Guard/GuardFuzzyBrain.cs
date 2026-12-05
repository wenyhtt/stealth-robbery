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

        // Visual clarity sets (continuous overlap across [0..1])
        float visNone = FuzzyLogic.LeftShoulder(inp.visualClarity,  0.05f, 0.25f);
        float visLow  = FuzzyLogic.Triangle(inp.visualClarity,      0.15f, 0.40f, 0.65f);
        float visHigh = FuzzyLogic.RightShoulder(inp.visualClarity, 0.50f, 0.80f);

        // Sound intensity sets
        float sndNone  = FuzzyLogic.LeftShoulder(inp.soundIntensity,  0.05f, 0.25f);
        float sndFaint = FuzzyLogic.Triangle(inp.soundIntensity,      0.15f, 0.45f, 0.75f);
        float sndLoud  = FuzzyLogic.RightShoulder(inp.soundIntensity, 0.60f, 0.85f);

        // Current alertness sets (memory)
        float alertCalm       = FuzzyLogic.LeftShoulder(inp.currentAlertness,  0.05f, 0.35f);
        float alertSuspicious = FuzzyLogic.Triangle(inp.currentAlertness,      0.20f, 0.50f, 0.80f);
        float alertAggressive = FuzzyLogic.RightShoulder(inp.currentAlertness, 0.65f, 0.90f);

        // === Step 2: Evaluate fuzzy rules (Sugeno order-0) ===

        float noStimuli = FuzzyLogic.And(visNone, sndNone);

        // High-stimulus & combined-stimulus rules
        float w1 = visHigh;                                           // Clear sight -> full chase
        float w2 = FuzzyLogic.And(visLow, sndLoud);                   // Glimpse + loud sound -> chase
        float w3 = FuzzyLogic.And(visLow, sndFaint);                  // Glimpse + faint sound -> confirm & chase

        // Single-stimulus investigation rules
        float w4 = FuzzyLogic.And(visLow, sndNone);                   // Glimpse only -> investigate
        float w5 = FuzzyLogic.And(visNone, sndLoud);                  // No sight + loud sound -> investigate
        float w6 = FuzzyLogic.And(visNone, sndFaint);                 // No sight + faint sound -> mild investigate

        // Memory escalation & persistence rules
        float w7  = FuzzyLogic.And(visLow, alertAggressive);          // Already chasing + glimpse -> keep chasing
        float w8  = FuzzyLogic.And(visLow, alertSuspicious);          // Already suspicious + glimpse -> escalate to chase
        float w9  = FuzzyLogic.And(noStimuli, alertAggressive);       // Lost stimuli while chasing -> active search
        float w10 = FuzzyLogic.And(noStimuli, alertSuspicious);       // Lost stimuli while suspicious -> cautious decay
        float w11 = FuzzyLogic.And(noStimuli, alertCalm);             // Calm + no stimuli -> patrol

        // === Step 3: Defuzzify (Sugeno weighted average) ===

        float[] weights = { w1, w2, w3, w4, w5, w6, w7, w8, w9, w10, w11 };

        float[] alertOutputs =
        {
            1.00f, // w1:  visHigh
            0.95f, // w2:  visLow & sndLoud
            0.75f, // w3:  visLow & sndFaint
            0.55f, // w4:  visLow & sndNone
            0.65f, // w5:  visNone & sndLoud
            0.42f, // w6:  visNone & sndFaint
            0.90f, // w7:  visLow & alertAggressive
            0.72f, // w8:  visLow & alertSuspicious
            0.50f, // w9:  noStimuli & alertAggressive
            0.25f, // w10: noStimuli & alertSuspicious
            0.00f  // w11: noStimuli & alertCalm
        };
        float targetAlertness = FuzzyLogic.DefuzzifySugeno(weights, alertOutputs, 0f);

        float[] speedOutputs =
        {
            ChaseSpeed,       // w1
            ChaseSpeed,       // w2
            ChaseSpeed,       // w3
            InvestigateSpeed, // w4
            InvestigateSpeed, // w5
            InvestigateSpeed, // w6
            ChaseSpeed,       // w7
            ChaseSpeed,       // w8
            InvestigateSpeed, // w9
            InvestigateSpeed, // w10
            PatrolSpeed       // w11
        };
        float targetSpeed = FuzzyLogic.DefuzzifySugeno(weights, speedOutputs, PatrolSpeed);

        return new Decision
        {
            targetAlertness = targetAlertness,
            targetSpeed     = targetSpeed,
            behavior        = BehaviorFromAlertness(targetAlertness)
        };
    }

    /// <summary>Maps a [0..1] alertness level to a discrete guard behavior state.</summary>
    public static Behavior BehaviorFromAlertness(float alertness)
    {
        if (alertness >= 0.70f) return Behavior.Chase;
        if (alertness >= 0.35f) return Behavior.Investigate;
        return Behavior.Patrol;
    }
}
