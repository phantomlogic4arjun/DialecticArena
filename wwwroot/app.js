

const topicInput = document.getElementById("topic");
const interactionModeInput = document.getElementById("interactionMode");

const responsesInput = document.getElementById("responsesPerAgent");
const maxTurnsInput = document.getElementById("maxTurns");

const responsesGroup = document.getElementById("responsesGroup");
const maxTurnsGroup = document.getElementById("maxTurnsGroup");

const startButton = document.getElementById("startButton");
const stopButton = document.getElementById("stopButton");

const transcript = document.getElementById("transcript");
const status = document.getElementById("status");

let controller = null;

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

// Set initial control visibility.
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
    argument.textContent = data.argument;

    card.append(heading, model, argument);
    transcript.appendChild(card);

    card.scrollIntoView({
        behavior: "smooth",
        block: "end"
    });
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

    const requestBody = {
        topic: topic,
        mode: mode
    };

    if (mode === "Adversarial") {
        requestBody.responsesPerAgent = Number(responsesInput.value);
    } else {
        requestBody.maxTurns = Number(maxTurnsInput.value);
    }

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

        while (true) {
            const { value, done } = await reader.read();

            if (done) break;

            buffer += decoder.decode(value, { stream: true });

            const events = buffer.split("\n\n");
            buffer = events.pop();

            for (const event of events) {
                const line = event
                    .split("\n")
                    .find(line => line.startsWith("data: "));

                if (!line) continue;

                const data = JSON.parse(line.substring(6));

                if (data.type === "turn") {
                    addTurn(data);

                    updateStatus(
                        `${data.agent} has responded. Waiting for next turn...`
                    );
                }
                else if (data.type === "completed") {
                    updateStatus(
                        `Interaction completed · ${data.totalTurns} responses`
                    );
                }
                else if (data.type === "error") {
                    throw new Error(data.message);
                }
            }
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
