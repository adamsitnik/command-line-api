_dotnet_bash_complete()
{
    local fullpath=$(type -p "${COMP_WORDS[0]}")
    local completions=$(DOTNET_SUGGEST_SHELL=bash dotnet-suggest get --executable "${fullpath}" --position "${COMP_POINT}" -- "${COMP_LINE}")

    local word="${COMP_WORDS[COMP_CWORD]}"
    local completion quote='' escaped=false completion_prefix='' char next index
    COMPREPLY=()

    for ((index = 0; index < ${#word}; index++)); do
        char="${word:index:1}"
        if [[ $quote == "'" ]]; then
            if [[ $char == "'" ]]; then quote=''; else completion_prefix+="$char"; fi
            continue
        fi
        if [[ $escaped == true ]]; then
            completion_prefix+="$char"
            escaped=false
            continue
        fi
        if [[ $quote == '"' ]]; then
            if [[ $char == '"' ]]; then quote=''; continue; fi
            if [[ $char == '\' && $((index + 1)) -lt ${#word} ]]; then
                next="${word:index+1:1}"
                case $next in '"'|\\|'$'|'`') escaped=true; continue;; esac
            fi
            completion_prefix+="$char"
            continue
        fi
        if [[ $char == '\' ]]; then escaped=true; continue; fi
        case $char in
            "'"|'"') quote=$char;;
            *) completion_prefix+="$char";;
        esac
    done
    if [[ $escaped == true ]]; then completion_prefix+='\'; fi

    # Keep each output record as data instead of splitting command substitution.
    while IFS= read -r completion; do
        if [[ -n $completion && $completion == "$completion_prefix"* ]]; then
            if [[ $quote == "'" ]]; then
                completion=${completion//\'/"'\\''"}
            elif [[ $quote == '"' ]]; then
                completion=${completion//\\/"\\\\"}
                completion=${completion//\$/"\\\$"}
                completion=${completion//\`/"\\\`"}
                completion=${completion//\"/"\\\""}
            elif [[ ! $completion =~ ^[[:alnum:]_./,:@%+=-]+$ ]]; then
                printf -v escaped '%q' "$completion"
                completion=$escaped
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
