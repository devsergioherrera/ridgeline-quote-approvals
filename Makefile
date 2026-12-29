# Run "make" to see every command.
# Needs Docker, curl and jq. "make test" also needs the .NET 10 SDK.
SHELL := /bin/bash
.DEFAULT_GOAL := help
.SILENT:
MAKEFLAGS += --no-print-directory

API_PORT ?= 5080
export API_PORT
export HOST_UID := $(shell id -u)
export HOST_GID := $(shell id -g)

API := http://127.0.0.1:$(API_PORT)
ID ?= DQ-24106
NOW = $(shell date +%s%N)

# $(call as,USER) starts a request signed in as that user.
as = curl -sS -H "X-User-Id: $(1)" -H "Content-Type: application/json"

# $(call wait,DRAFT,STATUS) waits until the worker moves the quote to that status.
wait = for i in {1..100}; do $(call as,S01) $(API)/quotes/$(1) | jq -e '.status == "$(2)"' >/dev/null && break; sleep 0.3; done

# $(call approve,USER,DRAFT) approves and accepts the open flags, as a person does after reading them.
approve = $(call as,$(1)) $(API)/quotes/$(2)/approve \
	-d "$$($(call as,$(1)) $(API)/quotes/$(2) | jq -c '{acknowledged_flag_ids: [.flags[]? | select(.is_open) | .id]}')" \
	| jq -r 'if .detail then "  $(1): refused (\(.status)), \(.detail)" else "  $(1): \(.draft_id) is now \(.status)" end'

# $(call show,DRAFT) prints the route and flags of a quote.
show = $(call as,S01) $(API)/quotes/$(1) | jq -r '"  \(.draft_id): \(.status), discount \(.effective_discount_pct)%, approver \(.approver_id // "specialist only")", (.flags[] | "    flag: \(.reason)")'

# $(call draft,ID,DISCOUNT) is a small valid draft for a West customer.
draft = {"draft_id":"$(1)","rfq_id":"RFQ-$(1)","customer_id":"C1002","created_at":"2026-10-12T09:26:00-05:00","prepared_by":"S01","proposed_discount_pct":$(2),"lines":[{"line":1,"part_number":"RL104165","description":"Bearing","quantity":5,"unit":"EA","extraction_confidence":0.97}]}

.PHONY: help up down reset logs test load quotes results audit metrics demo \
	demo-specialist demo-manager demo-backup demo-vp demo-duplicate demo-roles \
	demo-bulk demo-rule-change demo-old-data demo-stock-down

help: ## Show this list
	awk -F ':.*## ' '/^##@/{print "\n" substr($$0, 5)} /^[a-z-]+:.*## /{printf "  make %-18s %s\n", $$1, $$2}' $(firstword $(MAKEFILE_LIST))

##@ Service
up: ## Start everything and print the Swagger link
	docker compose up -d --build
	for i in {1..60}; do curl -sf $(API)/health >/dev/null && break; sleep 0.5; done
	curl -sf $(API)/health && echo "Ready: http://localhost:$(API_PORT)/swagger"

down: ## Stop everything and keep the data
	docker compose down

reset: ## Delete all quotes and audits and start clean (asks first)
	read -rp "This runs 'docker compose down -v' and deletes all quotes and audits. Continue? [y/N] " answer; [ "$$answer" = y ]
	docker compose down -v
	$(MAKE) up

logs: ## Follow the service logs
	docker compose logs -f api

##@ Tests
test: ## Run the automated tests and show what each one checks
	dotnet test tests --nologo --logger "console;verbosity=normal"

##@ Data
load: ## Load the 10 sample drafts and show how they were routed
	$(call as,S01) -X POST $(API)/drafts/import-sample | jq -r 'group_by(.outcome)[] | "\(length) drafts: \(.[0].outcome)"'
	$(call wait,DQ-24110,Duplicate)
	$(MAKE) quotes

quotes: ## Show every quote and its status
	$(call as,S01) $(API)/quotes \
		| jq -r '["DRAFT","STATUS","NET","DISCOUNT","APPROVER","DUPLICATE OF"], (.[] | [.draft_id, .status, .net_total // "-", .effective_discount_pct // "-", .approver_id // "-", .duplicate_of // "-"]) | @tsv' \
		| column -t -s $$'\t'

results: ## Show outputs/routing_results.json
	jq . outputs/routing_results.json

audit: ## Show the history of one quote: make audit ID=DQ-24106
	$(call as,S01) "$(API)/audit?entity_key=$(ID)" \
		| jq -r '["TIME","WHO","ACTION","BEFORE","AFTER","DETAIL"], (.[] | [.occurred_at[11:19], .actor, .action, .status_before // "-", .status_after // "-", .detail // "-"]) | @tsv' \
		| column -t -s $$'\t'

metrics: ## Show quotes received and mean time to approval
	$(call as,S01) $(API)/metrics/quotes | jq .

##@ Demo (run "make load" first)
demo: load demo-specialist demo-manager demo-backup demo-vp demo-duplicate demo-roles demo-bulk demo-rule-change demo-old-data demo-stock-down ## Run every demo below, in order
	echo; echo "== Audit of $(ID)"; $(MAKE) audit
	echo; echo "== Metrics"; $(MAKE) metrics

demo-specialist: ## Small quote: a specialist is enough
	echo; echo "== Specialist only: DQ-24101, 8% discount"
	$(call approve,S01,DQ-24101)

demo-manager: ## Discount over 15%: regional manager
	echo; echo "== Regional manager: DQ-24102, 18% discount, West"
	$(call approve,S01,DQ-24102)
	$(call wait,DQ-24102,AwaitingApprover)
	$(call approve,U01,DQ-24102)

demo-backup: ## Manager is away: the backup approves
	echo; echo "== Backup: DQ-24106 is over 25,000 USD, and manager U02 is away, so U04 approves"
	$(call approve,S01,DQ-24106)
	$(call wait,DQ-24106,AwaitingApprover)
	$(call approve,U02,DQ-24106)
	$(call approve,U04,DQ-24106)

demo-vp: ## Discount over 25%: VP of Sales
	echo; echo "== VP: DQ-24103 proposes 22%, but contract prices raise it over 25%"
	$(call show,DQ-24103)
	$(call approve,S01,DQ-24103)
	$(call wait,DQ-24103,AwaitingApprover)
	$(call approve,U05,DQ-24103)

demo-duplicate: ## Same request twice: no second approval
	echo; echo "== Duplicate: DQ-24110 repeats DQ-24102"
	$(call as,S01) $(API)/quotes/DQ-24110 | jq -r '"  \(.draft_id) is \(.status) of \(.duplicate_of), approval steps: \(.steps | length)"'

demo-roles: ## Wrong person or unknown user: refused
	echo; echo "== Roles: a manager cannot skip the specialist, and unknown users are rejected"
	$(call approve,U04,DQ-24109)
	$(call as,NOBODY) -o /dev/null -w "  NOBODY: HTTP %{http_code}\n" $(API)/quotes

demo-bulk: ## Bulk receive and approve: flagged quotes are refused
	echo; echo "== Bulk: two clean drafts and one flagged quote (DQ-24108)"
	n=$(NOW); \
	$(call as,S01) $(API)/drafts/bulk -d '[$(call draft,B1-'$$n',5),$(call draft,B2-'$$n',5)]' >/dev/null; \
	$(call wait,B2-$$n,SpecialistReview); \
	$(call as,S01) $(API)/quotes/bulk-approve -d '{"draft_ids":["B1-'$$n'","B2-'$$n'","DQ-24108"]}' \
		| jq -r '.[] | "  \(.draft_id): \(if .is_approved then "approved" else "refused, \(.error)" end)"'

demo-rule-change: ## Change a rule without a release, then restore it
	echo; echo "== Rule change: U04 lowers the manager limit from 15% to 10%, then a 12% draft arrives"
	rule=$$($(call as,U04) $(API)/rules | jq -c '.[] | select(.name == "Discount over 15%")'); \
	save() { $(call as,U04) -X PUT $(API)/rules/$$(jq .id <<<"$$rule") -d "$$1" >/dev/null; }; \
	restore() { save "$$rule"; echo "  Limit restored"; }; trap restore EXIT; \
	save "$$(jq -c '.conditions[0].value = 10' <<<"$$rule")"; \
	n=$(NOW); $(call as,S01) $(API)/drafts -d '$(call draft,R-'$$n',12)' >/dev/null; \
	$(call wait,R-$$n,SpecialistReview); $(call show,R-$$n)

demo-old-data: ## Move the policy clock 8 days: stock and prices are flagged
	echo; echo "== Old data: the policy clock moves to October 20"
	clock() { $(call as,S01) -X PUT $(API)/clock -d "{\"fixed_time\":\"$$1T09:30:00-05:00\"}" >/dev/null; }; \
	restore() { clock 2026-10-12; echo "  Clock restored"; }; trap restore EXIT; \
	clock 2026-10-20; \
	n=$(NOW); $(call as,S01) $(API)/drafts -d '$(call draft,O-'$$n',5)' >/dev/null; \
	$(call wait,O-$$n,SpecialistReview); $(call show,O-$$n)

demo-stock-down: ## Stop the stock API: retries, then a flag (about 15 s)
	echo; echo "== Stock API down: the service retries with backoff, then flags the quote"
	restore() { docker compose start stock-api 2>/dev/null; echo "  Stock API restarted"; }; trap restore EXIT; \
	docker compose stop -t 1 stock-api 2>/dev/null; \
	n=$(NOW); $(call as,S01) $(API)/drafts -d '$(call draft,D-'$$n',5)' >/dev/null; \
	$(call wait,D-$$n,SpecialistReview); $(call show,D-$$n)
