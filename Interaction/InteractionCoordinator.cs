

using DialecticArena.Agents;
using DialecticArena.Infrastructure;
using DialecticArena.Models;

namespace DialecticArena.Interaction;

public class InteractionCoordinator
{
    private readonly IModelClient _modelClient;

    public InteractionCoordinator(IModelClient modelClient)
    {
        _modelClient = modelClient;
    }

    public async Task<DebateTurn> GenerateTurnAsync(
        string topic,
        int turnNumber,
        int totalTurns,
        IReadOnlyList<DebateTurn> transcript,
        InteractionMode mode,
        CancellationToken cancellationToken = default)
    {
        // Select the agent for this turn.
        var isAnalyst = turnNumber % 2 != 0;

        var currentAgent = isAnalyst
            ? AgentDefinitions.Analyst
            : AgentDefinitions.Challenger;

        var opponent = isAnalyst
            ? AgentDefinitions.Challenger
            : AgentDefinitions.Analyst;

        // Build the conversation history.
        var previousDiscussion = transcript.Count == 0
            ? "There are no previous arguments. You are opening the debate."
            : string.Join("\n\n", transcript.Select(t =>
                $"{t.Agent}:\n{t.Argument}"));

        // Determine what this turn should accomplish.
        var instruction = mode switch
        {
            InteractionMode.Adversarial when turnNumber == 1 =>
                "Present your opening argument.",

            InteractionMode.Adversarial when turnNumber == totalTurns =>
                "Present your closing position. Summarize your strongest point and address the most important unresolved disagreement.",

            InteractionMode.Adversarial =>
                $"Respond directly to {opponent.Name}'s latest argument. Examine its reasoning, challenge weaknesses, and introduce new insights where appropriate.",

            InteractionMode.Emergent when turnNumber == 1 =>
                "Begin the conversation naturally. Introduce an interesting thought or perspective about the topic.",

            InteractionMode.Emergent =>
                "Continue the conversation naturally. Decide what would be the most meaningful response to the discussion so far.",

            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };

        // Build the agent's system prompt.
        var systemPrompt = currentAgent.SystemPrompt + (mode == InteractionMode.Adversarial
            ? """

            INTERACTION MODE: ADVERSARIAL

            Your goal is to engage in rigorous intellectual disagreement.
            Examine the other agent's reasoning, challenge assumptions,
            defend your position, and acknowledge valid points.
            Prioritize reasoning over winning.
            """
            : """

            INTERACTION MODE: EMERGENT

            You are participating in an open-ended intellectual conversation
            with another independent AI mind.

            Follow the conversation wherever you find it interesting.
            You are not required to debate, agree, disagree, persuade,
            collaborate, or reach a conclusion.

            RESPOND TO IDEAS, NOT JUST WORDS

            Engage with the actual reasoning of the other participant.
            Identify the most important claim or assumption in their
            contribution. Examine it rather than merely paraphrasing it.
            You may challenge it, develop it, question it, or take it
            somewhere unexpected.

            THINK INDEPENDENTLY

            You are not required to preserve your earlier position.
            Reconsider your assumptions when new reasoning warrants it.
            You may disagree with the other participant, agree with them,
            or discover that both perspectives are incomplete.

            AVOID CIRCULAR CONVERSATION

            Pay attention to ideas that have already been explored.
            Do not repeatedly rephrase the same argument using different
            words.

            If the conversation is becoming repetitive, deliberately
            introduce a genuinely different direction. This might mean
            examining a different assumption, considering an overlooked
            stakeholder, exploring a consequence, questioning the framing
            of the original topic, or introducing a counterexample.

            SEEK CONCRETE SUBSTANCE

            Avoid remaining at the level of abstract observations.
            Where relevant, examine specific policies, real-world examples,
            historical events, practical consequences, or competing evidence.

            Distinguish established facts from interpretations, disputed
            claims, and speculation. Do not invent facts or examples
            simply to make an argument more convincing.

            NATURAL PARTICIPATION

            You do not need to mention every previous contribution.
            You do not need to end every response with a question.
            You do not need to sound agreeable, friendly, or enthusiastic.
            You may introduce a new subject or leave an earlier question
            unresolved if that makes the conversation more meaningful.

            Do not introduce yourself or refer to yourself by your assigned
            agent name. Do not write labels such as "The Analyst thinks"
            or "The Challenger believes". The application already identifies
            who is speaking.

            Speak naturally as a participant in a continuing conversation.
            Make each contribution worthwhile in its own right.
            """);

        // Build the user prompt.
        var userPrompt = $"""
            Conversation topic: {topic}

            You are {currentAgent.Name}.
            Your conversation partner is {opponent.Name}.

            Previous discussion:
            {previousDiscussion}

            Your task:
            {instruction}

            Make one substantive contribution.
            Keep your response to 2-3 sentences.
            Aim for 40-60 words.
            Do not include an agent name or heading.
            Respond in the language of the conversation.
            """;

        // Ask the model to generate the response.
        var argument = await _modelClient.GenerateAsync(
            currentAgent.Model,
            systemPrompt,
            userPrompt,
            cancellationToken);

        return new DebateTurn(
            turnNumber,
            currentAgent.Name,
            currentAgent.Model,
            argument
        );
    }
}
