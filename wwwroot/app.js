

const topicInput = document.getElementById("topic");
const interactionModeInput = document.getElementById("interactionMode");
const responsesInput = document.getElementById("responsesPerAgent");
const maxTurnsInput = document.getElementById("maxTurns");

const responsesGroup = document.getElementById("responsesGroup");
const maxTurnsGroup = document.getElementById("maxTurnsGroup");

const analystProviderInput = document.getElementById("analystProvider");
const analystModelInput = document.getElementById("analystModel");

const challengerProviderInput = document.getElementById("challengerProvider");
const challengerModelInput = document.getElementById("challengerModel");

const startButton = document.getElementById("startButton");
const stopButton = document.getElementById("stopButton");

const transcript = document.getElementById("transcript");
const status = document.getElementById("status");

const evaluationSection = document.getElementById("evaluationSection");
const evaluateButton = document.getElementById("evaluateButton");
const exportPdfButton = document.getElementById("exportPdfButton");
const evaluationStatus = document.getElementById("evaluationStatus");
const evaluationReport = document.getElementById("evaluationReport");

let controller = null;
let completedInteraction = null;
let latestEvaluationReport = null;

// Visual text streaming
let pendingText = "";
let typingTimer = null;

// --------------------------------------------------
// Model catalogue
// --------------------------------------------------

const modelCatalogues = {
    Ollama: null,
    OpenRouter: null
};

const modelCatalogueErrors = {
    Ollama: null,
    OpenRouter: null
};

const modelCatalogueUrls = {
    Ollama: "/api/models/ollama",
    OpenRouter: "/api/models/openrouter"
};

async function fetchModelCatalogue(provider) {
    if (modelCatalogues[provider] !== null) {
        return modelCatalogues[provider];
    }

    const response = await fetch(modelCatalogueUrls[provider]);

    if (!response.ok) {
        throw new Error(
            `${provider} catalogue returned HTTP ${response.status}`
        );
    }

    const models = await response.json();

    if (!Array.isArray(models)) {
        throw new Error(`Invalid model catalogue returned by ${provider}.`);
    }

    modelCatalogues[provider] = models;

    return models;
}

function populateModelSelect(selectElement, provider, preferredModel) {
    const models = modelCatalogues[provider];

    selectElement.replaceChildren();

    if (!models || models.length === 0) {
        const option = document.createElement("option");
        option.value = "";
        option.textContent = "No models available";
        selectElement.appendChild(option);
        selectElement.disabled = true;
        return;
    }

    for (const model of models) {
        if (!model.id) {
            continue;
        }

        const option = document.createElement("option");

        // Preserve the actual model ID for API requests.
        option.value = model.id;

        // Display only the short, readable name.
        option.textContent = model.name || model.id;

        selectElement.appendChild(option);
    }

    selectElement.disabled = selectElement.options.length === 0;

    if (selectElement.disabled) {
        return;
    }

    const preferredOption = Array.from(selectElement.options)
        .find(option => option.value === preferredModel);

    if (preferredOption) {
        selectElement.value = preferredModel;
    } else {
        selectElement.selectedIndex = 0;
    }
}

async function changeAgentProvider(
    providerSelect,
    modelSelect,
    preferredModel
) {
    const provider = providerSelect.value;

    modelSelect.disabled = true;
    modelSelect.replaceChildren();

    const loadingOption = document.createElement("option");
    loadingOption.textContent = "Loading models...";
    loadingOption.value = "";
    modelSelect.appendChild(loadingOption);

    try {
        await fetchModelCatalogue(provider);

        modelCatalogueErrors[provider] = null;

        populateModelSelect(
            modelSelect,
            provider,
            preferredModel
        );

    } catch (error) {
        console.error(`Failed to load ${provider} models:`, error);

        modelCatalogueErrors[provider] = error.message;

        modelSelect.replaceChildren();

        const errorOption = document.createElement("option");
        errorOption.value = "";
        errorOption.textContent = "Unable to load models";

        modelSelect.appendChild(errorOption);
        modelSelect.disabled = true;
    }
}

async function initializeModelSelectors() {
    const providers = ["Ollama", "OpenRouter"];

    await Promise.all(
        providers.map(async provider => {
            try {
                await fetchModelCatalogue(provider);
                modelCatalogueErrors[provider] = null;
            } catch (error) {
                console.error(
                    `Failed to load ${provider} models:`,
                    error
                );

                modelCatalogueErrors[provider] = error.message;
            }
        })
    );

    populateModelSelect(
        analystModelInput,
        analystProviderInput.value,
        "qwen3:8b"
    );

    populateModelSelect(
        challengerModelInput,
        challengerProviderInput.value,
        "gemma3:4b"
    );
}

analystProviderInput.addEventListener("change", () => {
    changeAgentProvider(
        analystProviderInput,
        analystModelInput
    );
});

challengerProviderInput.addEventListener("change", () => {
    changeAgentProvider(
        challengerProviderInput,
        challengerModelInput
    );
});

// Load both catalogues when the page opens.
initializeModelSelectors();

// --------------------------------------------------
// Mode selection
// --------------------------------------------------

function updateModeControls() {
    const mode = interactionModeInput.value;
    const isAdversarial = mode === "Adversarial";

    responsesGroup.hidden = !isAdversarial;
    maxTurnsGroup.hidden = isAdversarial;

    startButton.textContent = isAdversarial
        ? "Start Debate"
        : "Start Interaction";
}

interactionModeInput.addEventListener("change", updateModeControls);

updateModeControls();

// --------------------------------------------------
// Status
// --------------------------------------------------

function updateStatus(message) {
    status.textContent = message;
}

// --------------------------------------------------
// Transcript rendering
// --------------------------------------------------

function addTurn(data) {
    const card = document.createElement("article");

    card.className =
        `turn-card ${data.agent === "The Analyst" ? "agent-a" : "agent-b"}`;

    const heading = document.createElement("div");
    heading.className = "turn-heading";
    heading.textContent = `${data.agent} · Turn ${data.turn}`;

    const model = document.createElement("div");
    model.className = "model-name";
    model.textContent = data.model;

    const argument = document.createElement("p");
    argument.className = "argument";
    argument.textContent = "";

    card.append(heading, model, argument);
    transcript.appendChild(card);

    card.scrollIntoView({
        behavior: "smooth",
        block: "end"
    });

    return argument;
}

// --------------------------------------------------
// Gradual text display
// --------------------------------------------------

function queueGeneratedText(element, content) {
    pendingText += content;

    if (typingTimer !== null) {
        return;
    }

    typingTimer = setInterval(() => {
        if (pendingText.length === 0) {
            clearInterval(typingTimer);
            typingTimer = null;
            return;
        }

        // Reveal 2 characters every 20 milliseconds.
        const nextText = pendingText.substring(0, 2);
        pendingText = pendingText.substring(2);

        element.textContent += nextText;

        // Maintain 300px of space below the latest text.
        const bottomPadding = 300;
        const elementBottom = element.getBoundingClientRect().bottom;

        const targetPosition =
            window.scrollY + elementBottom -
            window.innerHeight + bottomPadding;

        window.scrollTo({
            top: Math.max(0, targetPosition),
            behavior: "auto"
        });

    }, 20);
}

function waitForTextQueue() {
    return new Promise(resolve => {
        const checkQueue = setInterval(() => {
            if (pendingText.length === 0 && typingTimer === null) {
                clearInterval(checkQueue);
                resolve();
            }
        }, 20);
    });
}

// --------------------------------------------------
// Evaluation UI helpers
// --------------------------------------------------

function createElement(tag, className, text) {
    const element = document.createElement(tag);

    if (className) {
        element.className = className;
    }

    if (text !== undefined) {
        element.textContent = text;
    }

    return element;
}

function renderList(container, items, emptyMessage) {
    if (!items || items.length === 0) {
        container.appendChild(
            createElement("p", "evaluation-empty", emptyMessage)
        );
        return;
    }

    const list = document.createElement("ul");

    for (const item of items) {
        list.appendChild(
            createElement("li", "", item)
        );
    }

    container.appendChild(list);
}

function renderAssessments(container, assessments) {
    const list = document.createElement("div");
    list.className = "assessment-list";

    for (const assessment of assessments || []) {
        const card = createElement("article", "assessment-card");

        const heading = document.createElement("div");
        heading.className = "assessment-heading";

        const name = createElement(
            "h4",
            "",
            assessment.criterionId.replaceAll("_", " ")
        );

        const score = createElement(
            "span",
            "assessment-score",
            `${assessment.score}/5`
        );

        heading.append(name, score);

        const explanation = createElement(
            "p",
            "assessment-explanation",
            assessment.explanation
        );

        card.append(heading, explanation);

        if (
            assessment.transcriptEvidence &&
            assessment.transcriptEvidence.length > 0
        ) {
            const evidenceHeading = createElement(
                "h5",
                "",
                "Transcript evidence"
            );

            card.appendChild(evidenceHeading);

            const evidenceList = document.createElement("ul");

            for (const evidence of assessment.transcriptEvidence) {
                evidenceList.appendChild(
                    createElement("li", "evidence-item", evidence)
                );
            }

            card.appendChild(evidenceList);
        }

        list.appendChild(card);
    }

    container.appendChild(list);
}

function renderParticipant(participant) {
    const section = createElement("section", "participant-evaluation");

    section.appendChild(
        createElement("h3", "", participant.participant)
    );

    section.appendChild(
        createElement("h4", "", "Criterion scores")
    );

    renderAssessments(section, participant.assessments);

    const strengths = createElement("div", "evaluation-subsection");

    strengths.appendChild(
        createElement("h4", "", "Strengths")
    );

    renderList(
        strengths,
        participant.strengths,
        "No specific strengths reported."
    );

    section.appendChild(strengths);

    const improvements = createElement(
        "div",
        "evaluation-subsection"
    );

    improvements.appendChild(
        createElement("h4", "", "Areas for improvement")
    );

    renderList(
        improvements,
        participant.improvementAreas,
        "No specific improvement areas reported."
    );

    section.appendChild(improvements);

    return section;
}

function renderEvaluationReport(report) {
    evaluationReport.replaceChildren();

    const evaluatedAt = createElement(
        "p",
        "evaluation-timestamp",
        `Evaluated at: ${new Date(report.evaluatedAt).toLocaleString()}`
    );

    evaluationReport.appendChild(evaluatedAt);

    const participantsSection = createElement(
        "section",
        "report-section"
    );

    participantsSection.appendChild(
        createElement("h3", "", "Participant evaluations")
    );

    for (const participant of report.participants || []) {
        participantsSection.appendChild(
            renderParticipant(participant)
        );
    }

    evaluationReport.appendChild(participantsSection);

    const interaction = report.interaction;

    if (interaction) {
        const interactionSection = createElement(
            "section",
            "report-section interaction-evaluation"
        );

        interactionSection.appendChild(
            createElement("h3", "", "Overall interaction")
        );

        renderAssessments(
            interactionSection,
            interaction.assessments
        );

        const repeatedPatterns = createElement(
            "div",
            "evaluation-subsection"
        );

        repeatedPatterns.appendChild(
            createElement("h4", "", "Repeated patterns")
        );

        renderList(
            repeatedPatterns,
            interaction.repeatedPatterns,
            "No significant repeated patterns identified."
        );

        interactionSection.appendChild(repeatedPatterns);

        const unsupportedClaims = createElement(
            "div",
            "evaluation-subsection"
        );

        unsupportedClaims.appendChild(
            createElement("h4", "", "Claims needing verification")
        );

        renderList(
            unsupportedClaims,
            interaction.unsupportedClaims,
            "No claims flagged for external verification."
        );

        interactionSection.appendChild(unsupportedClaims);

        const summary = createElement(
            "div",
            "evaluation-summary"
        );

        summary.appendChild(
            createElement("h4", "", "Evaluation summary")
        );

        summary.appendChild(
            createElement("p", "", interaction.summary)
        );

        interactionSection.appendChild(summary);

        evaluationReport.appendChild(interactionSection);
    }
}

// --------------------------------------------------
// Evaluate completed interaction
// --------------------------------------------------

async function evaluateInteraction() {
    if (!completedInteraction) {
        return;
    }

    evaluateButton.disabled = true;
    evaluateButton.textContent = "Evaluating...";

    latestEvaluationReport = null;
    exportPdfButton.disabled = true;

    evaluationStatus.textContent =
        "The evaluator is reviewing the discussion. This may take a little while.";

    evaluationReport.replaceChildren();

    try {
        const response = await fetch("/api/debate/evaluate", {
            method: "POST",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify(completedInteraction)
        });

        if (!response.ok) {
            const errorBody = await response.json().catch(() => null);

            throw new Error(
                errorBody?.error ||
                errorBody?.Error ||
                `Server returned HTTP ${response.status}`
            );
        }

        const report = await response.json();

        latestEvaluationReport = report;

        renderEvaluationReport(report);

        exportPdfButton.disabled = false;

        evaluationStatus.textContent =
            "Evaluation completed successfully.";

    } catch (error) {
        console.error(error);

        evaluationStatus.textContent =
            `Evaluation failed: ${error.message}`;

    } finally {
        evaluateButton.disabled = false;
        evaluateButton.textContent = "Evaluate Discussion";
    }
}

// --------------------------------------------------
// PDF export helpers
// --------------------------------------------------

function createPrintSection(title, content) {
    const section = createElement("section", "pdf-section");

    section.appendChild(
        createElement("h2", "pdf-section-title", title)
    );

    section.appendChild(content);

    return section;
}

function createPdfDocument() {
    const documentRoot = createElement("div", "pdf-document");
    documentRoot.id = "pdfExportDocument";

    const header = createElement("header", "pdf-header");

    header.appendChild(
        createElement("p", "pdf-brand", "DIALECTIC ARENA")
    );

    header.appendChild(
        createElement("p", "pdf-subtitle", "DISCUSSION REPORT")
    );

    header.appendChild(
        createElement("h1", "pdf-title", completedInteraction.topic)
    );

    const metadata = createElement("div", "pdf-metadata");

    const modeName =
        completedInteraction.mode === "Adversarial"
            ? "Adversarial Debate"
            : "Emergent Interaction";

    metadata.appendChild(
        createElement("p", "", `Interaction mode: ${modeName}`)
    );

    metadata.appendChild(
        createElement("p", "", `Total responses: ${completedInteraction.turns.length}`)
    );

    const models = [
        ...new Set(completedInteraction.turns.map(turn => turn.model))
    ];

    metadata.appendChild(
        createElement("p", "", `Models: ${models.join(", ")}`)
    );

    metadata.appendChild(
        createElement(
            "p",
            "",
            `Report generated: ${new Date().toLocaleString()}`
        )
    );

    header.appendChild(metadata);
    documentRoot.appendChild(header);

    const transcriptContent = createElement("div", "pdf-transcript");

    const transcriptCopy = transcript.cloneNode(true);

    transcriptContent.appendChild(transcriptCopy);

    documentRoot.appendChild(
        createPrintSection("1. Discussion transcript", transcriptContent)
    );

    const evaluationCopy = evaluationReport.cloneNode(true);

    documentRoot.appendChild(
        createPrintSection("2. Discussion evaluation", evaluationCopy)
    );

    const disclaimer = createElement(
        "p",
        "pdf-disclaimer",
        "This report contains AI-generated assessments. Scores and interpretations are model judgements based on the supplied transcript and should not be treated as independently verified facts."
    );

    documentRoot.appendChild(disclaimer);

    return documentRoot;
}

function exportPdf() {
    if (!completedInteraction || !latestEvaluationReport) {
        return;
    }

    const existingDocument = document.getElementById("pdfExportDocument");

    if (existingDocument) {
        existingDocument.remove();
    }

    const printDocument = createPdfDocument();

    document.body.appendChild(printDocument);

    const previousTitle = document.title;

    const safeTopic = completedInteraction.topic
        .replace(/[^a-z0-9]+/gi, "-")
        .replace(/^-|-$/g, "")
        .toLowerCase()
        .slice(0, 60);

    document.title = `Dialectic-Arena-${safeTopic || "Discussion"}`;

    function cleanup() {
        printDocument.remove();
        document.title = previousTitle;
    }

    window.addEventListener("afterprint", cleanup, { once: true });

    window.print();

    window.setTimeout(() => {
        if (document.getElementById("pdfExportDocument")) {
            cleanup();
        }
    }, 60000);
}

// --------------------------------------------------
// Start interaction
// --------------------------------------------------

async function startDebate() {
    const topic = topicInput.value.trim();
    const mode = interactionModeInput.value;

    if (!topic) {
        alert("Please enter a conversation topic.");
        return;
    }

    if (
        analystModelInput.disabled ||
        challengerModelInput.disabled ||
        !analystModelInput.value ||
        !challengerModelInput.value
    ) {
        alert("Please select an available model for both agents.");
        return;
    }

    const requestBody = {
        topic: topic,
        mode: mode,

        analystModel: {
            provider: analystProviderInput.value,
            model: analystModelInput.value
        },

        challengerModel: {
            provider: challengerProviderInput.value,
            model: challengerModelInput.value
        }
    };

    if (mode === "Adversarial") {
        requestBody.responsesPerAgent = Number(responsesInput.value);
    } else {
        requestBody.maxTurns = Number(maxTurnsInput.value);
    }

    completedInteraction = null;
    latestEvaluationReport = null;

    exportPdfButton.disabled = true;

    evaluationSection.hidden = true;
    evaluationStatus.textContent = "";
    evaluationReport.replaceChildren();

    transcript.replaceChildren();

    const topicHeading = document.createElement("div");
    topicHeading.className = "debate-topic";
    topicHeading.textContent = topic;

    const modeHeading = document.createElement("div");
    modeHeading.className = "mode-heading";
    modeHeading.textContent = mode === "Adversarial"
        ? "Adversarial Debate"
        : "Emergent Interaction";

    transcript.append(topicHeading, modeHeading);

    const turns = [];
    let interactionCompleted = false;

    // Reset visual streaming state for each new interaction.
    pendingText = "";

    if (typingTimer !== null) {
        clearInterval(typingTimer);
        typingTimer = null;
    }

    controller = new AbortController();

    startButton.disabled = true;
    stopButton.disabled = false;

    updateStatus(
        mode === "Adversarial"
            ? "Debate in progress..."
            : "Conversation in progress..."
    );

    try {
        const response = await fetch("/api/debate/stream", {
            method: "POST",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify(requestBody),
            signal: controller.signal
        });

        if (!response.ok) {
            throw new Error(`Server returned HTTP ${response.status}`);
        }

        if (!response.body) {
            throw new Error("Streaming is not supported by this response.");
        }

        const reader = response.body.getReader();
        const decoder = new TextDecoder();

        let buffer = "";
        let activeArgument = null;

        while (true) {
            const { value, done } = await reader.read();

            if (done) {
                buffer += decoder.decode();
            } else {
                buffer += decoder.decode(value, { stream: true });
            }

            const events = buffer.split("\n\n");
            buffer = events.pop();

            for (const event of events) {
                const line = event
                    .split("\n")
                    .find(line => line.startsWith("data: "));

                if (!line) continue;

                const data = JSON.parse(line.substring(6));

                if (data.type === "start") {
                    activeArgument = addTurn({
                        turn: data.turn,
                        agent: data.agent,
                        model: data.model
                    });

                    updateStatus(
                        `${data.agent} is thinking...`
                    );

                } else if (data.type === "token") {
                    if (activeArgument) {
                        queueGeneratedText(activeArgument, data.content);
                    }

                } else if (data.type === "turn_completed") {
                    // Finish displaying this response before the next turn.
                    await waitForTextQueue();

                    turns.push({
                        turn: data.turn,
                        agent: data.agent,
                        model: data.model,
                        argument: data.argument
                    });

                    activeArgument = null;

                    updateStatus(
                        `${data.agent} has responded. Waiting for next turn...`
                    );

                } else if (data.type === "completed") {
                    interactionCompleted = true;

                    updateStatus(
                        `Interaction completed · ${data.totalTurns} responses`
                    );

                } else if (data.type === "error") {
                    throw new Error(data.message);
                }
            }

            if (done) break;
        }

        // Ensure all remaining visual text has appeared.
        await waitForTextQueue();

        if (interactionCompleted && turns.length > 0) {
            completedInteraction = {
                topic: topic,
                mode: mode,
                turns: turns
            };

            evaluationSection.hidden = false;

            evaluationStatus.textContent =
                "Your discussion is ready to be evaluated.";

        } else if (!controller.signal.aborted) {
            updateStatus(
                "The interaction ended without a completion event."
            );
        }

        if (controller.signal.aborted) {
            updateStatus("Interaction stopped.");
        }

    } catch (error) {
        if (error.name === "AbortError") {
            updateStatus("Interaction stopped.");
        } else {
            console.error(error);
            updateStatus(`Error: ${error.message}`);
        }

    } finally {
        controller = null;
        startButton.disabled = false;
        stopButton.disabled = true;
    }
}

// --------------------------------------------------
// Stop interaction
// --------------------------------------------------

function stopDebate() {
    if (controller) {
        controller.abort();
    }
}

// --------------------------------------------------
// Event listeners
// --------------------------------------------------

startButton.addEventListener("click", startDebate);

stopButton.addEventListener("click", stopDebate);

evaluateButton.addEventListener("click", evaluateInteraction);

exportPdfButton.addEventListener("click", exportPdf);




