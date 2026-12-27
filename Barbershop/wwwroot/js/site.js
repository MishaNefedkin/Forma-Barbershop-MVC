function choiceRadio(name, option) {
    const input = document.createElement("input");
    input.type = "radio";
    input.name = name;
    input.value = option.value;
    input.required = true;
    return input;
}

const booking = document.querySelector("[data-reservation]");

if (booking) {
    const service = booking.querySelector("#Form_ServiceId");
    const serviceChoices = booking.querySelector("[data-service-choices]");
    const services = Array.from(service.options).slice(1);

    if (services.length) {
        const choices = services.map((option) => {
            const label = document.createElement("label");
            label.className = "service-choice";

            const radio = choiceRadio(service.name, option);
            radio.checked = option.selected;

            const name = document.createElement("span");
            name.className = "service-choice-name";
            name.textContent = option.dataset.name;
            if (option.dataset.archiveLabel) {
                const archiveLabel = document.createElement("small");
                archiveLabel.textContent = option.dataset.archiveLabel;
                name.append(archiveLabel);
            }

            const price = document.createElement("span");
            price.className = "price";
            price.textContent = option.dataset.price;
            label.append(radio, name, price);
            return label;
        });
        serviceChoices.querySelector(".service-choices").replaceChildren(...choices);
        service.disabled = true;
        booking.querySelector("[data-service-select]").hidden = true;
        serviceChoices.hidden = false;
    }

    const slot = booking.querySelector("#Form_SlotId");
    const slots = Array.from(slot.options).slice(1);
    const hours = booking.querySelector("[data-slot-options]");
    const summary = booking.querySelector("[data-slot-summary]");

    if (slots.length) {
        const current = slot.selectedOptions[0];
        const slotFieldName = slot.name;
        const calendar = booking.querySelector("[data-booking-calendar]");
        const calendarDays = calendar.querySelector("[data-calendar-days]");
        const monthTitle = calendar.querySelector("[data-calendar-month]");
        const previousMonth = calendar.querySelector("[data-calendar-previous]");
        const nextMonth = calendar.querySelector("[data-calendar-next]");
        const dateError = calendar.querySelector("[data-calendar-error]");
        const monthFormat = new Intl.DateTimeFormat("pl-PL", { month: "long", year: "numeric", timeZone: "UTC" });
        const dateFormat = new Intl.DateTimeFormat("pl-PL", { dateStyle: "full", timeZone: "UTC" });
        const slotsByDay = new Map();
        for (const option of slots) {
            const day = option.dataset.day;
            if (!slotsByDay.has(day)) {
                slotsByDay.set(day, []);
            }
            slotsByDay.get(day).push(option);
        }
        const months = [...new Set(Array.from(slotsByDay.keys(), (day) => day.slice(0, 7)))];
        let selectedDay = current?.dataset.day ?? "";
        let monthIndex = selectedDay ? months.indexOf(selectedDay.slice(0, 7)) : 0;

        slot.disabled = true;
        booking.querySelector("[data-slot-select]").hidden = true;
        booking.querySelector("[data-slot-choices]").hidden = false;
        calendar.hidden = false;

        const showHours = (selectedId = "") => {
            dateError.hidden = true;
            const available = slotsByDay.get(selectedDay) ?? [];
            summary.hidden = available.length > 0;

            const choices = available.map((option) => {
                const label = document.createElement("label");
                label.className = "slot-choice";

                const input = choiceRadio(slotFieldName, option);
                input.checked = option.value === selectedId;

                const time = document.createElement("span");
                time.textContent = option.dataset.time;
                label.append(input, time);
                return label;
            });
            hours.replaceChildren(...choices);
        };

        const showMonth = () => {
            const month = months[monthIndex];
            const [year, monthNumber] = month.split("-").map(Number);
            const first = new Date(`${month}-01T00:00:00Z`);
            const startColumn = (first.getUTCDay() + 6) % 7 + 1;
            const daysInMonth = new Date(Date.UTC(year, monthNumber, 0)).getUTCDate();
            const days = document.createDocumentFragment();
            monthTitle.textContent = monthFormat.format(first);
            previousMonth.disabled = monthIndex === 0;
            nextMonth.disabled = monthIndex === months.length - 1;

            for (let number = 1; number <= daysInMonth; number++) {
                const day = `${month}-${String(number).padStart(2, "0")}`;
                const button = document.createElement("button");
                button.className = "calendar-day";
                button.type = "button";
                button.textContent = number;
                button.disabled = !slotsByDay.has(day);
                button.setAttribute("aria-label", dateFormat.format(new Date(`${day}T00:00:00Z`)));
                button.setAttribute("aria-pressed", String(day === selectedDay));
                if (number === 1) {
                    button.style.gridColumnStart = startColumn;
                }
                button.addEventListener("click", () => {
                    if (day === selectedDay) {
                        return;
                    }
                    calendarDays.querySelector('[aria-pressed="true"]')?.setAttribute("aria-pressed", "false");
                    selectedDay = day;
                    button.setAttribute("aria-pressed", "true");
                    showHours();
                });
                days.append(button);
            }
            calendarDays.replaceChildren(days);
        };

        for (const [button, direction] of [[previousMonth, -1], [nextMonth, 1]]) {
            button.addEventListener("click", () => {
                monthIndex += direction;
                selectedDay = "";
                showMonth();
                showHours();
                if (button.disabled) {
                    calendarDays.querySelector(".calendar-day:enabled").focus();
                }
            });
        }

        booking.addEventListener("submit", (event) => {
            if (!selectedDay) {
                event.preventDefault();
                dateError.textContent = "Wybierz datę wizyty.";
                dateError.hidden = false;
                calendarDays.querySelector(".calendar-day:enabled").focus();
                return;
            }

            if (booking.dataset.reservationGuest === "true") {
                event.preventDefault();
                const serviceId = booking.querySelector("[data-service-choices] input:checked")?.value;
                const slotId = booking.querySelector("[data-slot-choices] input:checked")?.value;
                if (!serviceId || !slotId) {
                    return;
                }

                const returnUrl = `/Reservations/Create?serviceId=${encodeURIComponent(serviceId)}&slotId=${encodeURIComponent(slotId)}`;
                window.location.href = `${booking.action}?returnUrl=${encodeURIComponent(returnUrl)}`;
            }
        });

        showMonth();
        showHours(current?.value);
    }

    const customer = booking.querySelector("#Form_CustomerName");
    if (customer) {
        const validateName = () => customer.setCustomValidity(
            customer.value && !customer.value.trim() ? "Podaj imię i nazwisko." : ""
        );
        customer.addEventListener("input", validateName);
        validateName();
    }
}

const register = document.querySelector("[data-register]");
if (register) {
    const password = register.querySelector("#Password");
    const confirmation = register.querySelector("#ConfirmPassword");
    const validatePassword = () => {
        password.setCustomValidity(
            password.value && !/^(?=.*[a-z])(?=.*[A-Z])(?=.*[0-9])(?=.*[^a-zA-Z0-9]).{8,128}$/.test(password.value)
                ? "Hasło musi mieć co najmniej 8 znaków, małą i dużą literę, cyfrę oraz znak specjalny."
                : ""
        );
        confirmation.setCustomValidity(
            confirmation.value && confirmation.value !== password.value ? "Hasła muszą być takie same." : ""
        );
    };
    password.addEventListener("input", validatePassword);
    confirmation.addEventListener("input", validatePassword);
}

const slotEditor = document.querySelector("[data-slot-editor]");
if (slotEditor) {
    const mode = slotEditor.querySelector("[data-slot-mode]");
    const range = slotEditor.querySelector("[data-slot-range]");
    const rangeInputs = range.querySelectorAll("input");
    const updateMode = () => {
        const wholeDay = mode.value === "true";
        range.hidden = !wholeDay;
        range.disabled = !wholeDay;
        for (const input of rangeInputs) {
            input.required = wholeDay;
        }
    };
    mode.addEventListener("change", updateMode);
    updateMode();
}

document.querySelectorAll("form[data-confirm]").forEach((form) => {
    form.addEventListener("submit", (event) => {
        if (!window.confirm(form.dataset.confirm)) {
            event.preventDefault();
        }
    });
});
