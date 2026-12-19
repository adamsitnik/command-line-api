_dotnet_bash_complete()
{
    local fullpath=$(type -p "${COMP_WORDS[0]}")
    local completions=$(DOTNET_SUGGEST_SHELL=bash dotnet-suggest get --executable "${fullpath}" --position "${COMP_POINT}" -- "${COMP_LINE}")

    local word="${COMP_WORDS[COMP_CWORD]}"
    local completion quote='' char next index
    COMPREPLY=()

    for ((index = 0; index < ${#word}; index++)); do
        char="${word:index:1}"
        if [[ $quote == "'" ]]; then
            if [[ $char == "'" ]]; then quote=''; fi
            continue
        fi
        if [[ $quote == '"' ]]; then
            if [[ $char == '"' ]]; then quote=''; continue; fi
            if [[ $char == '\' && $((index + 1)) -lt ${#word} ]]; then
                next="${word:index+1:1}"
                if [[ $next == '"' || $next == '\' ]]; then index=$((index + 1)); fi
            fi
            continue
        fi
        if [[ $char == '\' ]]; then index=$((index + 1)); elif [[ $char == "'" || $char == '"' ]]; then quote=$char; fi
    done

    # The application matched the label; the returned insertion text can differ.
    while IFS= read -r completion; do
        if [[ -n $completion ]]; then
            if [[ $quote == "'" ]]; then
                completion=${completion//\'/"'\\''"}
            elif [[ $quote == '"' ]]; then
                completion=${completion//\\/"\\\\"}
                completion=${completion//\$/"\\\$"}
                completion=${completion//\`/"\\\`"}
                completion=${completion//\"/"\\\""}
            elif [[ ! $completion =~ ^[[:alnum:]_./,:@%+=-]+$ ]]; then
                printf -v completion '%q' "$completion"
            fi
            COMPREPLY+=("$completion")
        fi
    done <<< "$completions"
}

_dotnet_bash_register_complete()
{
    if command -v dotnet-suggest &>/dev/null; then
        local IFS=$'\n'
        complete -F _dotnet_bash_complete $(dotnet-suggest list)
    fi
}

_dotnet_bash_register_complete
export DOTNET_SUGGEST_SCRIPT_VERSION="1.0.5"
