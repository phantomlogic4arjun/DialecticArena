
using System.Text;
using DialecticArena.Agents;
using DialecticArena.Infrastructure;
using DialecticArena.Models;

namespace DialecticArena.Interaction;

public class InteractionCoordinator
{
    private readonly ModelClientResolver _modelClientResolver;

    public InteractionCoordinator(ModelClientResolver modelClientResolver)
    {
        _modelClientResolver = modelClientResolver;
    }

    public async Task<DebateTurn> GenerateTurnAsync(
        string topic,
        int turnNumber,
        int totalTurns,
        IReadOnlyList<DebateTurn> transcript,
        InteractionMode mode,
        CancellationToken cancellationToken = default,
        ModelSelection? analystModel = null,
        ModelSelection? challengerModel = null)
    {
        var turnContext = PrepareTurn(
            topic,
            turnNumber,
            totalTurns,
            transcript,
            mode,
            analystModel,
            challengerModel);

        var argument = await turnContext.ModelClient.GenerateAsync(
            turnContext.ModelName,
            turnContext.SystemPrompt,
            turnContext.UserPrompt,
            cancellationToken);

        return new DebateTurn(
            turnNumber,
            turnContext.AgentName,
            turnContext.ModelName,
            argument);
    }

    public async Task<DebateTurn> StreamTurnAsync(
        string topic,
        int turnNumber,
        int totalTurns,
        IReadOnlyList<DebateTurn> transcript,
        InteractionMode mode,
        Func<string, Task> onChunk,
        CancellationToken cancellationToken = default,
        ModelSelection? analystModel = null,
        ModelSelection? challengerModel = null)
    {
        var turnContext = PrepareTurn(
            topic,
            turnNumber,
            totalTurns,
            transcript,
            mode,
            analystModel,
            challengerModel);

        var argumentBuilder = new StringBuilder();

        await turnContext.ModelClient.StreamAsync(
            turnContext.ModelName,
            turnContext.SystemPrompt,
            turnContext.UserPrompt,
            async chunk =>
            {
                argumentBuilder.Append(chunk);
                await onChunk(chunk);
            },
            cancellationToken);

        return new DebateTurn(
            turnNumber,
            turnContext.AgentName,
            turnContext.ModelName,
            argumentBuilder.ToString());
    }

    private (
        IModelClient ModelClient,
        string ModelName,
        string AgentName,
        string SystemPrompt,
        string UserPrompt
    ) PrepareTurn(
        string topic,
        int turnNumber,
        int totalTurns,
        IReadOnlyList<DebateTurn> transcript,
        InteractionMode mode,
        ModelSelection? analystModel,
        ModelSelection? challengerModel)
    {
        var isAnalyst = turnNumber % 2 != 0;

        var currentAgent = isAnalyst
            ? AgentDefinitions.Analyst
            : AgentDefinitions.Challenger;

        var opponent = isAnalyst
            ? AgentDefinitions.Challenger
            : AgentDefinitions.Analyst;

        var previousDiscussion = transcript.Count == 0
            ? "There are no previous arguments. You are opening the debate."
            : string.Join("\n\n", transcript.Select(t =>
                $"{t.Agent}:\n{t.Argument}"));

        var instruction = mode switch
        {
            InteractionMode.Adversarial when turnNumber == 1 =>
                "Present your opening argument.",

            InteractionMode.Adversarial when turnNumber == totalTurns =>
                "Present your closing position. Summarize your strongest point and address the most important unresolved disagreement.",

            InteractionMode.Adversarial =>
                "Respond directly to the previous contribution. Examine its reasoning, challenge weaknesses, and introduce new insights where appropriate.",

            InteractionMode.Emergent when turnNumber == 1 =>
                "Begin the conversation naturally. Introduce an interesting thought or perspective about the topic.",

            InteractionMode.Emergent =>
                "Continue the conversation naturally. Decide what would be the most meaningful response to the discussion so far.",

            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };

        var systemPrompt = currentAgent.SystemPrompt + (mode == InteractionMode.Adversarial
            ? """

            INTERACTION MODE: ADVERSARIAL

            Your goal is to engage in rigorous intellectual disagreement.
            Examine the other participant's reasoning, challenge assumptions,
            defend your position, and acknowledge valid points.
            Prioritize reasoning over winning.

            ADDRESSING YOUR CONVERSATION PARTNER

            You are speaking directly to another participant.
            Address them naturally as "you" when appropriate.

            Never refer to your conversation partner as "the Analyst",
            "the Challenger", or by any other assigned role or agent name.
            Do not describe their arguments in the third person when
            you can address them directly.

            For example:
            - Say "You are overlooking an important assumption."
            - Do not say "The Challenger is overlooking an assumption."
            - Say "I disagree with your conclusion."
            - Do not say "I disagree with the Challenger's conclusion."

            These role names are internal application labels only.
            They are not part of your conversation.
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

            ADDRESSING YOUR CONVERSATION PARTNER

            Address the other participant naturally as "you" when appropriate.
            Never refer to them as "the Analyst", "the Challenger",
            or by any other assigned role or agent name.

            These role names are internal application labels only.
            They are not part of your conversation.

            Do not introduce yourself or refer to yourself by your assigned
            agent name. Do not write labels such as "The Analyst thinks"
            or "The Challenger believes". The application already identifies
            who is speaking.

            Speak naturally as a participant in a continuing conversation.
            Make each contribution worthwhile in its own right.
            """);

        var userPrompt = $"""
            Conversation topic: {topic}

            You are participating in a conversation with another AI.
            Your conversation partner is the participant who spoke previously.

            Previous discussion:
            {previousDiscussion}

            Your task:
            {instruction}

            Make one substantive contribution.
            Keep your response to 2-3 sentences.
            Aim for 40-60 words.
            Do not include an agent name or heading.

            Address the other participant directly as "you" when appropriate.
            Never call them "the Analyst" or "the Challenger".
            These are internal application labels, not conversational identities.

            Respond in the language of the conversation.
            """;

        var selectedModel = isAnalyst
            ? analystModel
            : challengerModel;

        var (modelClient, modelName) = _modelClientResolver.Resolve(
            selectedModel,
            currentAgent.Model);

        return (
            modelClient,
            modelName,
            currentAgent.Name,
            systemPrompt,
            userPrompt
        );
    }
}

